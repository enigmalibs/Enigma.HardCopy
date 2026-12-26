using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.Desktop.UnitTests.TestDoubles;
using Enigma.HardCopy.Desktop.Views;
using Enigma.HardCopy.TestSupport;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests.Services;

/// <summary>
/// The card a long operation runs behind. The operation always runs: neither a missing overlay nor a late report may
/// stop it.
/// </summary>
public sealed class ProgressOverlayTests(HeadlessAvaloniaFixture<TestApp> ui)
{
    private readonly FakeOverlayService _service = new();
    private readonly RecordingLogger<ProgressOverlay> _logger = new();

    [Fact]
    public async Task ARun_ShowsOneCard_WithItsStageAndItsCancel()
        => await ui.RunAsync(async () =>
        {
            ProgressOverlay overlay = new(_service, _logger);
            RelayCommand cancel = new(static () => { });

            await overlay.ShowAsync("title", cancel, TestContext.Current.CancellationToken);
            ProgressOverlayCard card = Assert.IsType<ProgressOverlayCard>(_service.Shown);
            Assert.Equal("title", card.Title);
            Assert.Same(cancel, card.CancelCommand);
            Assert.True(card.IsIndeterminate);

            overlay.Update("stage", isIndeterminate: false, percent: 40d);
            Assert.Equal("stage", card.Message);
            Assert.False(card.IsIndeterminate);
            Assert.Equal(40d, card.Progress);

            await overlay.HideAsync(TestContext.Current.CancellationToken);
            Assert.Null(_service.Shown);

            overlay.Update("too late");
            Assert.Equal("stage", card.Message);
            Assert.Empty(_logger.Entries);
        });

    [Fact]
    public async Task AMissingHost_IsLogged_NotThrown()
        => await ui.RunAsync(async () =>
        {
            _service.HasHost = false;
            ProgressOverlay overlay = new(_service, _logger);

            await overlay.ShowAsync("title", cancellationToken: TestContext.Current.CancellationToken);
            overlay.Update("stage");
            await overlay.HideAsync(TestContext.Current.CancellationToken);

            Assert.Equal([LogLevel.Error, LogLevel.Error], _logger.Entries.Select(entry => entry.Level));
        });

    // A scrim that stays up leaves the window unusable: the token may end the wait, never the hiding.
    [Fact]
    public async Task ACancelledToken_KeepsACardFromComing_NotFromGoing()
        => await ui.RunAsync(async () =>
        {
            ProgressOverlay overlay = new(_service, _logger);
            CancellationToken cancelled = new(canceled: true);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => overlay.ShowAsync("title", cancellationToken: cancelled));
            Assert.Null(_service.Shown);

            await overlay.ShowAsync("title", cancellationToken: TestContext.Current.CancellationToken);
            await overlay.HideAsync(cancelled);
            Assert.Null(_service.Shown);
        });
}
