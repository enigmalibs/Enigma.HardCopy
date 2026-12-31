using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Enigma.HardCopy.Recover.Camera;
using Enigma.HardCopy.TestSupport;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.HardCopy.Recover.UnitTests.Camera;

/// <summary>
/// The rules between the camera and the page: a code is read whatever becomes of the picture, and a camera that fails on
/// every frame does not fill the log.
/// </summary>
public sealed class CameraFrameHandlerTests
{
    private readonly RecordingLogger<CameraFrameHandler> _logger = new();
    private readonly RecordingLogger<FrameCodeReader> _readerLogger = new();
    private readonly List<string> _delivered = [];
    private readonly FrameCodeReader _reader;

    private Func<byte[], IReadOnlyList<string>> _decode = static frame => [$"code {frame[0]}"];

    /// <summary>Initializes a new instance of the <see cref="CameraFrameHandlerTests"/> class.</summary>
    public CameraFrameHandlerTests()
    {
        _reader = new FrameCodeReader(
            _delivered.AddRange,
            _readerLogger,
            static action => action(),
            (frame, _, _, _) => _decode(frame));
    }

    [Fact]
    public async Task AFrame_IsRead_AndShown()
    {
        List<YuvFrame> shown = [];
        CameraFrameHandler handler = Create(shown.Add);
        handler.Start();

        await TakeAsync(handler, 7);

        Assert.Equal(["code 7"], _delivered);
        Assert.Equal(7, Assert.Single(shown).Y[0]);
        Assert.Empty(_logger.Entries);
    }

    [Fact]
    public async Task APreviewThatAlwaysFails_CostsNoCode_AndOneLogEntryPerScan()
    {
        CameraFrameHandler handler = Create(static _ => throw new ArgumentException("a layout nobody foresaw"));

        handler.Start();
        await TakeAsync(handler, 1);
        await TakeAsync(handler, 2);
        Assert.Equal(["code 1", "code 2"], _delivered);
        Assert.Equal(LogLevel.Error, Assert.Single(_logger.Entries).Level);

        handler.Stop();
        handler.Start();
        await TakeAsync(handler, 3);
        Assert.Equal(["code 1", "code 2", "code 3"], _delivered);
        Assert.Equal(2, _logger.Entries.Count);
    }

    // The colour planes are copied for the picture. A device that delivers none is still good enough to read codes.
    [Fact]
    public async Task AFrameWithoutColours_IsRead()
    {
        CameraFrameHandler handler = Create(static _ => { });
        handler.Start();

        handler.Take([9], 1, 1, 1, 1, static () => throw new InvalidOperationException("a plane without a buffer"));
        await _reader.LastRead;

        Assert.Equal(["code 9"], _delivered);
        Assert.Single(_logger.Entries);
    }

    [Fact]
    public async Task ADecoderThatAlwaysFails_IsLoggedOncePerScan_AndThePictureIsStillShown()
    {
        int shown = 0;
        _decode = static _ => throw new InvalidDataException("a bad frame");
        CameraFrameHandler handler = Create(_ => shown++);
        handler.Start();

        await TakeAsync(handler, 1);
        await TakeAsync(handler, 2);

        Assert.Equal(2, shown);
        Assert.Single(_readerLogger.Entries);
        Assert.Empty(_logger.Entries);
    }

    [Fact]
    public void FramesTheCameraDoesNotHandOver_AreLoggedOncePerScan()
    {
        CameraFrameHandler handler = Create(static _ => { });

        handler.Start();
        handler.ReportLostFrame(new InvalidOperationException("a frame without planes"));
        handler.ReportLostFrame(new InvalidOperationException("a frame without planes"));
        Assert.Single(_logger.Entries);

        handler.Start();
        handler.ReportLostFrame(new InvalidOperationException("a frame without planes"));
        Assert.Equal(2, _logger.Entries.Count);
    }

    // A log line names the class to look at: the camera builds these two, but the lines are theirs.
    [Fact]
    public void TheHandlerAndItsReader_LogUnderTheirOwnNames()
    {
        using RecordingLoggers loggers = new();
        CameraFrameHandler handler = new(static _ => { }, static _ => { }, loggers);

        handler.ReportLostFrame(new InvalidOperationException("a frame without planes"));

        Assert.Equal([typeof(FrameCodeReader).ToString(), typeof(CameraFrameHandler).ToString()], loggers.Categories);
        Assert.Equal(typeof(CameraFrameHandler).ToString(), Assert.Single(loggers.Entries).Category);
    }

    private CameraFrameHandler Create(Action<YuvFrame> show) => new(_reader, show, _logger);

    private async Task TakeAsync(CameraFrameHandler handler, byte luminance)
    {
        byte[] plane = [luminance];
        handler.Take(plane, 1, 1, 1, 1, () => new YuvFrame(plane, 1, [], [], 1, 1, 1, 1, 0));
        await _reader.LastRead;
    }
}
