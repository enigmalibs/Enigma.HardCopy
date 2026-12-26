using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.Desktop.ViewModels;
using Enigma.HardCopy.Desktop.Views;
using Enigma.HardCopy.TestSupport;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests.Services;

/// <summary>The About dialog asks nothing: one button, and it only closes.</summary>
public sealed class AboutDialogServiceTests(HeadlessAvaloniaFixture<TestApp> ui)
{
    [Fact]
    public async Task Show_PresentsTheAboutView_WithOneButton()
        => await ui.RunAsync(async () =>
        {
            FakeContentDialogService dialogs = new();

            await new AboutDialogService(dialogs).ShowAsync(TestContext.Current.CancellationToken);

            ContentDialog dialog = Assert.IsType<ContentDialog>(dialogs.Shown);
            Assert.IsType<AboutViewModel>(Assert.IsType<AboutView>(dialog.Content).DataContext);
            Assert.Equal(Strings.AboutClose, dialog.CloseButtonText);
            Assert.True(string.IsNullOrEmpty(dialog.PrimaryButtonText));
            Assert.True(string.IsNullOrEmpty(dialog.SecondaryButtonText));
            Assert.Equal(DefaultButton.Close, dialog.DefaultButton);
        });

    [Fact]
    public async Task ACancelledShow_ShowsNothing()
        => await ui.RunAsync(async () =>
        {
            FakeContentDialogService dialogs = new();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => new AboutDialogService(dialogs).ShowAsync(new CancellationToken(canceled: true)));

            Assert.Null(dialogs.Shown);
        });
}
