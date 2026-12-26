using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.HardCopy.Recover.Camera;
using Enigma.HardCopy.Recover.Controls;
using Enigma.HardCopy.Recover.UnitTests.TestDoubles;
using Enigma.HardCopy.TestSupport;
using Xunit;

namespace Enigma.HardCopy.Recover.UnitTests.Controls;

/// <summary>
/// The camera's picture on its way to the screen: one frame at a time, and nothing once nobody looks.
/// </summary>
public sealed class CameraPreviewTests(HeadlessAvaloniaFixture<TestApp> ui)
{
    private readonly FakeCameraScanner _scanner = new();

    [Fact]
    public async Task AFrame_FillsThePreview()
        => await ui.RunAsync(async () =>
        {
            Window window = await new CameraPreview { Source = _scanner }.ShowAsync(120, 80);

            _scanner.Deliver(Grey(200));
            await window.SettleAsync();

            Assert.Equal(200, window.ColourAt(1, 1).G);
            Assert.Equal(200, window.ColourAt(118, 78).G);
            window.Close();
        });

    // The camera is faster than the screen. A frame that comes too early is skipped, and the preview goes on after it.
    [Fact]
    public async Task AFrameThatComesBeforeTheLastIsDrawn_IsSkipped()
        => await ui.RunAsync(async () =>
        {
            Window window = await new CameraPreview { Source = _scanner }.ShowAsync(120, 80);

            _scanner.Deliver(Grey(200));
            _scanner.Deliver(Grey(100));
            await window.SettleAsync();
            Assert.Equal(200, window.ColourAt(60, 40).G);

            _scanner.Deliver(Grey(50));
            await window.SettleAsync();
            Assert.Equal(50, window.ColourAt(60, 40).G);
            window.Close();
        });

    [Fact]
    public async Task AFrameThatCannotBeConverted_DoesNotFreezeThePreview()
        => await ui.RunAsync(async () =>
        {
            Window window = await new CameraPreview { Source = _scanner }.ShowAsync(120, 80);

            Assert.Throws<ArgumentException>(() => _scanner.Deliver(Grey(200) with { Y = [] }));
            _scanner.Deliver(Grey(100));
            await window.SettleAsync();

            Assert.Equal(100, window.ColourAt(60, 40).G);
            window.Close();
        });

    [Fact]
    public async Task ThePreview_ListensOnlyWhileItIsOnTheScreen()
        => await ui.RunAsync(async () =>
        {
            CameraPreview preview = new() { Source = _scanner };
            Assert.False(_scanner.HasViewer);

            Window window = await preview.ShowAsync(120, 80);
            Assert.True(_scanner.HasViewer);

            // Its last frame is still on the way when it leaves.
            _scanner.Deliver(Grey(200));
            window.Content = null;
            await window.SettleAsync();
            Assert.False(_scanner.HasViewer);

            window.Content = preview;
            _scanner.Deliver(Grey(100));
            await window.SettleAsync();
            Assert.Equal(100, window.ColourAt(60, 40).G);
            window.Close();
        });

    [Fact]
    public async Task AnotherCamera_TakesOver()
        => await ui.RunAsync(async () =>
        {
            FakeCameraScanner other = new();
            CameraPreview preview = new() { Source = _scanner };
            Window window = await preview.ShowAsync(120, 80);

            preview.Source = other;

            Assert.False(_scanner.HasViewer);
            Assert.True(other.HasViewer);
            window.Close();
        });

    /// <summary>A small frame of one grey, whose two colour planes say "no colour".</summary>
    private static YuvFrame Grey(byte luminance)
    {
        const int Width = 12;
        const int Height = 8;
        byte[] neutral = [.. Enumerable.Repeat((byte)128, Width * Height / 4)];

        return new YuvFrame(
            [.. Enumerable.Repeat(luminance, Width * Height)],
            Width,
            neutral,
            neutral,
            Width / 2,
            1,
            Width,
            Height,
            0);
    }
}
