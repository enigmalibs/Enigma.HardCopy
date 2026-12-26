using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.Recover.Camera;
using Enigma.HardCopy.TestSupport;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.HardCopy.Recover.UnitTests.Camera;

/// <summary>
/// The reading beside the camera: one frame at a time, and no code after the scan was stopped.
/// </summary>
public sealed class FrameCodeReaderTests
{
    private readonly RecordingLogger<FrameCodeReader> _logger = new();
    private readonly List<string> _delivered = [];
    private readonly Queue<Action> _uiThread = new();
    private readonly List<byte> _read = [];

    private Func<byte[], IReadOnlyList<string>> _decode = static frame => [$"code {frame[0]}"];

    [Fact]
    public async Task TheCodesOfAFrame_AreDelivered_OnTheUiThread()
    {
        FrameCodeReader reader = Create();
        reader.Start();

        reader.Offer([7], 1, 1, 1, 1);
        await reader.LastRead;
        Assert.Empty(_delivered);

        RunUiThread();
        Assert.Equal(["code 7"], _delivered);
    }

    // Skipped, not queued: the camera has a newer frame by the time the reader is idle again.
    [Fact]
    public async Task AFrameOfferedDuringARead_IsSkipped()
    {
        using ManualResetEventSlim release = new();
        _decode = _ =>
        {
            release.Wait(TestContext.Current.CancellationToken);

            return [];
        };
        FrameCodeReader reader = Create();
        byte[] frame = [1];

        reader.Offer(frame, 1, 1, 1, 1);
        Task first = reader.LastRead;

        // The camera reuses its buffer at once.
        frame[0] = 2;
        reader.Offer(frame, 1, 1, 1, 1);
        Assert.Same(first, reader.LastRead);
        release.Set();
        await first;

        frame[0] = 3;
        reader.Offer(frame, 1, 1, 1, 1);
        await reader.LastRead;
        Assert.Equal([1, 3], _read);
    }

    [Fact]
    public async Task CodesReadBeforeTheStop_AreKeptIn()
    {
        FrameCodeReader reader = Create();
        reader.Start();
        reader.Offer([7], 1, 1, 1, 1);
        await reader.LastRead;

        reader.Stop();
        RunUiThread();

        Assert.Empty(_delivered);
    }

    [Fact]
    public async Task AFrameThatCannotBeRead_IsLogged_AndTheNextIsRead()
    {
        _decode = static _ => throw new InvalidDataException("a bad frame");
        FrameCodeReader reader = Create();
        reader.Start();
        reader.Offer([1], 1, 1, 1, 1);
        await reader.LastRead;
        Assert.Equal(LogLevel.Error, Assert.Single(_logger.Entries).Level);

        _decode = static _ => ["a code"];
        reader.Offer([2], 1, 1, 1, 1);
        await reader.LastRead;
        RunUiThread();

        Assert.Equal(["a code"], _delivered);
    }

    [Fact]
    public async Task AFrameWithoutCodes_BothersNobody()
    {
        _decode = static _ => [];
        FrameCodeReader reader = Create();
        reader.Start();

        reader.Offer([1], 1, 1, 1, 1);
        await reader.LastRead;

        Assert.Empty(_uiThread);
    }

    private FrameCodeReader Create() => new(
        _delivered.AddRange,
        _logger,
        _uiThread.Enqueue,
        (frame, _, _, _) =>
        {
            _read.Add(frame[0]);

            return _decode(frame);
        });

    private void RunUiThread()
    {
        while (_uiThread.TryDequeue(out Action? action))
        {
            action();
        }
    }
}
