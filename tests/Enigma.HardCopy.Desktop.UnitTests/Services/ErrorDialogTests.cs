using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.Desktop.ViewModels;
using Enigma.HardCopy.Desktop.Views;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Services;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests.Services;

/// <summary>The safety net's dialog.</summary>
public sealed class ErrorDialogTests(HeadlessAvaloniaFixture<TestApp> ui)
{
    private readonly FakeContentDialogService _dialogs = new();
    private readonly UnhandledErrorBatch _batch = new(new IOException("the disk is gone"));

    [Fact]
    public async Task Show_PresentsTheError_WithOneButton()
        => await ui.RunAsync(async () =>
        {
            await Create().ShowAsync(_batch, TestContext.Current.CancellationToken);

            ContentDialog dialog = Assert.IsType<ContentDialog>(_dialogs.Shown);
            Assert.IsType<UnhandledErrorViewModel>(Assert.IsType<UnhandledErrorView>(dialog.Content).DataContext);
            Assert.Equal(Strings.UnhandledErrorClose, dialog.CloseButtonText);
            Assert.True(string.IsNullOrEmpty(dialog.PrimaryButtonText));
        });

    [Fact]
    public async Task ACancelledShow_ShowsNothing()
        => await ui.RunAsync(async () =>
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => Create().ShowAsync(_batch, new CancellationToken(canceled: true)));

            Assert.Null(_dialogs.Shown);
        });

    private ErrorDialog Create()
    {
        ErrorDialog dialog = new(_dialogs);
        dialog.RegisterHost(new ContentDialog());

        return dialog;
    }
}
