using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Threading;
using Enigma.HardCopy.Core;
using Microsoft.Extensions.Logging;

namespace Enigma.HardCopy.Recover.Camera;

/// <summary>
/// Reads the codes out of a camera's frames, one frame at a time, and hands them over on the UI thread.
/// </summary>
/// <remarks>
/// <para>
/// <b>Frames are dropped, never queued.</b> Reading is slower than the camera. A frame offered while another is being read
/// is skipped without a copy, and the next idle moment takes the newest one rather than a queue of stale ones.
/// </para>
/// <para>
/// It knows nothing of the device the frames come from, so the rules above are tested without one.
/// </para>
/// </remarks>
public sealed class FrameCodeReader
{
    private readonly Action<IReadOnlyList<string>> _deliver;
    private readonly ILogger<FrameCodeReader> _logger;
    private readonly Action<Action> _post;
    private readonly Func<byte[], int, int, int, IReadOnlyList<string>> _read;

    /// <summary>Whether codes still go out. Read on the UI thread, after a read that may have outlived the scan.</summary>
    private volatile bool _delivering;

    /// <summary>Whether a frame that could not be read was logged since the last start. What fails for one, fails for all.</summary>
    private volatile bool _isFailureLogged;

    /// <summary>1 while a frame is being read, 0 when idle.</summary>
    private int _reading;

    /// <summary>Reused across frames. It belongs to the read while one runs, and to the caller of Offer otherwise.</summary>
    private byte[] _luminance = [];

    /// <summary>Initializes a new instance of the <see cref="FrameCodeReader"/> class.</summary>
    /// <param name="deliver">Takes the codes of a frame that has some. Called on the UI thread.</param>
    /// <param name="logger">Records a frame that could not be read; never a code's text.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public FrameCodeReader(Action<IReadOnlyList<string>> deliver, ILogger<FrameCodeReader> logger)
        : this(deliver, logger, static action => Dispatcher.UIThread.Post(action), ImageDecoder.ReadCodes)
    {
    }

    /// <summary>Initializes a new instance over another UI thread and another decoder, for the tests.</summary>
    /// <param name="deliver">Takes the codes of a frame that has some.</param>
    /// <param name="logger">Records a frame that could not be read.</param>
    /// <param name="post">Runs an action on the UI thread, later.</param>
    /// <param name="read">Reads the codes: the luminance, its width, its height and its row stride.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    internal FrameCodeReader(
        Action<IReadOnlyList<string>> deliver,
        ILogger<FrameCodeReader> logger,
        Action<Action> post,
        Func<byte[], int, int, int, IReadOnlyList<string>> read)
    {
        ArgumentNullException.ThrowIfNull(deliver);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(post);
        ArgumentNullException.ThrowIfNull(read);

        _deliver = deliver;
        _logger = logger;
        _post = post;
        _read = read;
    }

    /// <summary>Gets the read under way, or the last one.</summary>
    internal Task LastRead { get; private set; } = Task.CompletedTask;

    /// <summary>Lets codes out from here on.</summary>
    public void Start()
    {
        _isFailureLogged = false;
        _delivering = true;
    }

    /// <summary>Keeps every code in from here on, those of a frame that is being read included.</summary>
    public void Stop() => _delivering = false;

    /// <summary>Reads a frame in the background, unless an earlier one is still being read.</summary>
    /// <param name="luminance">The frame's luminance plane. Copied, so the caller may reuse it at once.</param>
    /// <param name="length">How many bytes of the array the plane takes.</param>
    /// <param name="width">The frame's width, in pixels.</param>
    /// <param name="height">The frame's height, in pixels.</param>
    /// <param name="rowStride">How many bytes apart the rows are.</param>
    /// <exception cref="ArgumentNullException"><paramref name="luminance"/> is <see langword="null"/>.</exception>
    public void Offer(byte[] luminance, int length, int width, int height, int rowStride)
    {
        ArgumentNullException.ThrowIfNull(luminance);

        if (Interlocked.CompareExchange(ref _reading, 1, 0) != 0)
        {
            return;
        }

        if (_luminance.Length < length)
        {
            _luminance = new byte[length];
        }

        Array.Copy(luminance, _luminance, length);
        LastRead = Task.Run(() => Read(_luminance, width, height, rowStride));
    }

    private void Read(byte[] luminance, int width, int height, int rowStride)
    {
        try
        {
            IReadOnlyList<string> codes = _read(luminance, width, height, rowStride);
            if (codes.Count > 0)
            {
                _post(() =>
                {
                    if (_delivering)
                    {
                        _deliver(codes);
                    }
                });
            }
        }
        catch (Exception ex)
        {
            // Nothing awaits this task; a failure must end here rather than vanish as an unobserved exception.
            if (!_isFailureLogged)
            {
                _isFailureLogged = true;
                _logger.LogError(ex, "A camera frame could not be read. Further ones are not logged in this scan.");
            }
        }
        finally
        {
            Volatile.Write(ref _reading, 0);
        }
    }
}
