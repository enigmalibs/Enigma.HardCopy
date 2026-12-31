using System;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;

namespace Enigma.HardCopy.Recover.Camera;

/// <summary>
/// What happens to each frame of a running camera: its codes are read, and its picture is shown.
/// </summary>
/// <remarks>
/// <para>
/// <b>The reading comes first, and does not depend on the picture.</b> A code is read from the brightness alone, and the
/// colours are for the preview. A device whose colour planes the preview cannot use still recovers a backup.
/// </para>
/// <para>
/// <b>A failure is logged once per scan.</b> What goes wrong with one frame goes wrong with all of them, thirty times a
/// second.
/// </para>
/// <para>
/// It knows nothing of the device the frames come from, so both rules are tested without one.
/// </para>
/// </remarks>
public sealed class CameraFrameHandler
{
    private readonly FrameCodeReader _reader;
    private readonly Action<YuvFrame> _show;
    private readonly ILogger<CameraFrameHandler> _logger;

    private volatile bool _isPictureFailureLogged;
    private volatile bool _isFrameFailureLogged;

    /// <summary>Initializes a new instance of the <see cref="CameraFrameHandler"/> class.</summary>
    /// <param name="deliver">Takes the codes of a frame that has some. Called on the UI thread.</param>
    /// <param name="show">Takes the picture of every frame. Called on the camera's thread.</param>
    /// <param name="loggers">
    /// Makes this class's logger and its reader's: they record a frame that could not be used, never a code's text.
    /// </param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public CameraFrameHandler(Action<IReadOnlyList<string>> deliver, Action<YuvFrame> show, ILoggerFactory loggers)
        : this(
            new FrameCodeReader(deliver, loggers.CreateLogger<FrameCodeReader>()),
            show,
            loggers.CreateLogger<CameraFrameHandler>())
    {
    }

    /// <summary>Initializes a new instance over another reader, for the tests.</summary>
    /// <param name="reader">Reads the codes.</param>
    /// <param name="show">Takes the picture of every frame.</param>
    /// <param name="logger">Records a frame that could not be used.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    internal CameraFrameHandler(FrameCodeReader reader, Action<YuvFrame> show, ILogger<CameraFrameHandler> logger)
    {
        ArgumentNullException.ThrowIfNull(reader);
        ArgumentNullException.ThrowIfNull(show);
        ArgumentNullException.ThrowIfNull(logger);

        _reader = reader;
        _show = show;
        _logger = logger;
    }

    /// <summary>Begins a scan: codes go out, and failures are logged again.</summary>
    public void Start()
    {
        _isPictureFailureLogged = false;
        _isFrameFailureLogged = false;
        _reader.Start();
    }

    /// <summary>Ends a scan. No code goes out from here on.</summary>
    public void Stop() => _reader.Stop();

    /// <summary>Takes one frame. Never throws over its picture.</summary>
    /// <param name="luminance">The frame's luminance plane. The caller may reuse it once this returns.</param>
    /// <param name="length">How many bytes of the array the plane takes.</param>
    /// <param name="width">The frame's width, in pixels.</param>
    /// <param name="height">The frame's height, in pixels.</param>
    /// <param name="rowStride">How many bytes apart the rows are.</param>
    /// <param name="getPicture">Makes the whole frame, colours included. Called once the reading is under way.</param>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="luminance"/> or <paramref name="getPicture"/> is <see langword="null"/>.
    /// </exception>
    public void Take(byte[] luminance, int length, int width, int height, int rowStride, Func<YuvFrame> getPicture)
    {
        ArgumentNullException.ThrowIfNull(luminance);
        ArgumentNullException.ThrowIfNull(getPicture);

        _reader.Offer(luminance, length, width, height, rowStride);

        try
        {
            _show(getPicture());
        }
        catch (Exception ex)
        {
            if (!_isPictureFailureLogged)
            {
                _isPictureFailureLogged = true;
                _logger.LogError(ex, "The camera's picture cannot be shown. Its codes are read all the same.");
            }
        }
    }

    /// <summary>Records a frame that could not even be taken from the camera.</summary>
    /// <param name="exception">What went wrong.</param>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> is <see langword="null"/>.</exception>
    public void ReportLostFrame(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        if (!_isFrameFailureLogged)
        {
            _isFrameFailureLogged = true;
            _logger.LogError(exception, "A camera frame could not be used. Further ones are not logged in this scan.");
        }
    }
}
