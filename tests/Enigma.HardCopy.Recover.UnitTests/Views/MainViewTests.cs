using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Recover.Resources;
using Enigma.HardCopy.Recover.Services;
using Enigma.HardCopy.Recover.UnitTests.TestDoubles;
using Enigma.HardCopy.Recover.ViewModels;
using Enigma.HardCopy.Recover.Views;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Recovery;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;
using Xunit;

namespace Enigma.HardCopy.Recover.UnitTests.Views;

/// <summary>
/// The phone's one page, drawn over its real ViewModel, from the introduction to a finished scan.
/// </summary>
public sealed class MainViewTests(HeadlessAvaloniaFixture<TestApp> ui)
{
    private readonly FakeCameraScanner _scanner = new();

    // Android has a family of this name. Where a test runs, there may be none.
    [Fact]
    public async Task AHash_IsDrawnInAFixedPitch()
    {
        Assert.SkipWhen(SKFontManager.Default.MatchFamily("monospace") is null, "This system has no family named monospace.");

        await ui.RunAsync(async () =>
        {
            TextBlock narrow = new() { Text = "iiii", Classes = { "mono" } };
            TextBlock wide = new() { Text = "WWWW", Classes = { "mono" } };
            Window window = await new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { narrow, wide },
            }.ShowAsync();

            Assert.Equal(wide.Bounds.Width, narrow.Bounds.Width, tolerance: 0.5);
            window.Close();
        });
    }

    [Fact]
    public async Task ThePage_FollowsTheScan()
        => await ui.RunAsync(async () =>
        {
            EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(2_000));
            ScanSessionViewModel session = Create();
            Window window = await new MainView { DataContext = session }.ShowAsync(412, 1200);
            Assert.True(window.CountColours() > 1);
            Assert.Contains(Strings.StartScanning, window.VisibleTexts());

            await session.StartScanningCommand.ExecuteAsync(null);
            _scanner.Show(backup.Codes[0], backup.Codes[1]);
            await window.SettleAsync();

            IReadOnlyList<string> texts = window.VisibleTexts();
            Assert.DoesNotContain(Strings.StartScanning, texts);
            Assert.Contains(BackupFixtures.FileName, texts);
            Assert.Contains(session.Progress.CodesText, texts);
            Assert.Contains(session.Progress.MissingText, texts);

            _scanner.Show([.. backup.Codes.Skip(2)]);
            await window.SettleAsync();
            Assert.Contains(Strings.SaveFile, window.VisibleTexts());
            window.Close();
        });

    [Fact]
    public async Task ACameraThatDoesNotStart_IsExplainedOnThePage()
        => await ui.RunAsync(async () =>
        {
            _scanner.NextStartResult = CameraStartResult.PermissionDenied;
            ScanSessionViewModel session = Create();
            Window window = await new MainView { DataContext = session }.ShowAsync(412, 1200);

            await session.StartScanningCommand.ExecuteAsync(null);
            await window.SettleAsync();

            Assert.Contains(session.CameraProblem, window.VisibleTexts());
            window.Close();
        });

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task TheCamerasSwitches_AreThere_WhenTheCameraHasThem(bool canZoom, bool hasLight)
        => await ui.RunAsync(async () =>
        {
            _scanner.CanZoom = canZoom;
            _scanner.HasLight = hasLight;
            ScanSessionViewModel session = Create();
            Window window = await new MainView { DataContext = session }.ShowAsync(412, 1200);

            await session.StartScanningCommand.ExecuteAsync(null);
            await window.SettleAsync();

            IReadOnlyList<string> texts = window.VisibleTexts();
            Assert.Equal(canZoom, texts.Contains(Strings.ZoomSwitch));
            Assert.Equal(hasLight, texts.Contains(Strings.LightSwitch));

            // A thumb has to hit them, and one alone takes the whole row.
            List<ToggleButton> switches = [.. window.GetVisualDescendants().OfType<ToggleButton>().Where(x => x.IsEffectivelyVisible)];
            Assert.All(switches, x => Assert.True(x.Bounds.Height >= 48));
            Assert.All(switches, x => Assert.Equal(switches.Count == 1, x.Bounds.Width > 250));

            foreach (ToggleButton toggle in switches)
            {
                toggle.IsChecked = true;
            }

            Assert.Equal(canZoom, _scanner.IsZoomed);
            Assert.Equal(hasLight, _scanner.IsLit);
            window.Close();
        });

    private ScanSessionViewModel Create()
    {
        FakeConfirmationService confirmations = new();

        return new ScanSessionViewModel(
            _scanner,
            new RecordingHapticFeedback(),
            new RecoveryProgress(RecoveryTexts.Wording, NullLogger<RecoveryProgress>.Instance),
            new RecoveredFileWriter(
                new FakeRecoveredFileSaver(),
                confirmations,
                RecoveryTexts.Wording,
                NullLogger<RecoveredFileWriter>.Instance),
            new UserInteraction(new FakeNotificationService(), confirmations),
            NullLogger<ScanSessionViewModel>.Instance);
    }
}
