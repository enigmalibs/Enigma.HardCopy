using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Resources;
using Enigma.HardCopy.UI.Services;
using Enigma.HardCopy.UI.UnitTests.TestDoubles;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.HardCopy.UI.UnitTests.Services;

/// <summary>
/// An outcome on its way to the info bar.
/// </summary>
public sealed class NotificationServiceTests(HeadlessAvaloniaFixture<TestApp> ui)
{
    private readonly FakeInfoBarService _infoBar = new();
    private readonly RecordingLogger<NotificationService> _logger = new();

    // Publish returns although the bar stays open: a command that waited for the user to close it would stay disabled.
    [Theory]
    [InlineData(MessageSeverity.Information, InfoBarSeverity.Info, nameof(UiStrings.NotificationInformationTitle))]
    [InlineData(MessageSeverity.Success, InfoBarSeverity.Success, nameof(UiStrings.NotificationSuccessTitle))]
    [InlineData(MessageSeverity.Warning, InfoBarSeverity.Warning, nameof(UiStrings.NotificationWarningTitle))]
    [InlineData(MessageSeverity.Error, InfoBarSeverity.Error, nameof(UiStrings.NotificationErrorTitle))]
    public async Task AMessage_IsShownWithItsSeverityAndTitle(
        MessageSeverity severity,
        InfoBarSeverity expected,
        string titleKey)
        => await ui.RunAsync(() =>
        {
            Create().Publish(new StatusMessage("what happened", severity));

            InfoBar bar = Assert.IsType<InfoBar>(_infoBar.Shown);
            Assert.Equal("what happened", bar.Message);
            Assert.Equal(expected, bar.Severity);
            Assert.Equal(typeof(UiStrings).GetProperty(titleKey)?.GetValue(null), bar.Title);
            Assert.False(_infoBar.Closed.Task.IsCompleted);
        });

    [Fact]
    public async Task AMissingHost_IsLogged_NotThrown()
        => await ui.RunAsync(() =>
        {
            _infoBar.HasHost = false;

            Create().Publish(StatusMessage.Success("done"));

            Assert.Equal(LogLevel.Error, Assert.Single(_logger.Entries).Level);
        });

    private NotificationService Create() => new(_infoBar, _logger);
}
