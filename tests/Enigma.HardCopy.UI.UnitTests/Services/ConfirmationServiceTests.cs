using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Resources;
using Enigma.HardCopy.UI.Services;
using Xunit;

namespace Enigma.HardCopy.UI.UnitTests.Services;

/// <summary>
/// The two questions. Whatever is not a plain yes is a no: one stands between a user and a file that is not what was
/// backed up, the other between them and an hour of scanning.
/// </summary>
public sealed class ConfirmationServiceTests(HeadlessAvaloniaFixture<TestApp> ui)
{
    private static readonly DiscardQuestion _discard = new()
    {
        Title = "title",
        Body = "body",
        ConfirmText = "discard",
        CancelText = "keep",
    };

    private readonly FakeContentDialogService _dialogs = new();

    [Theory]
    [InlineData(DialogResult.Primary, true)]
    [InlineData(DialogResult.Secondary, false)]
    [InlineData(DialogResult.Close, false)]
    [InlineData(DialogResult.None, false)]
    public async Task OnlyThePrimaryButton_IsAgreement(DialogResult answer, bool agreed)
        => await ui.RunAsync(async () =>
        {
            _dialogs.Answer = answer;

            Assert.Equal(agreed, await Create().ConfirmUnverifiedSaveAsync("aaa", "bbb"));
            Assert.Equal(agreed, await Create().ConfirmDiscardAsync());
        });

    [Fact]
    public async Task TheUnverifiedSave_NamesBothHashes_AndOffersTheSafeAnswerFirst()
        => await ui.RunAsync(async () =>
        {
            await Create().ConfirmUnverifiedSaveAsync("recorded-hash", "rebuilt-hash");

            ContentDialog dialog = Assert.IsType<ContentDialog>(_dialogs.Shown);
            string[] texts = [.. Texts(Assert.IsType<StackPanel>(dialog.Content))];
            Assert.Equal(
                [
                    UiStrings.ConfirmUnverifiedSaveBody,
                    UiStrings.ConfirmUnverifiedSaveExpectedLabel,
                    "recorded-hash",
                    UiStrings.ConfirmUnverifiedSaveActualLabel,
                    "rebuilt-hash",
                ],
                texts);
            Assert.Equal(UiStrings.ConfirmUnverifiedSaveConfirm, dialog.PrimaryButtonText);
            Assert.Equal(UiStrings.ConfirmUnverifiedSaveCancel, dialog.CloseButtonText);
            AssertIsAWarning(dialog);
        });

    [Fact]
    public async Task TheDiscardQuestion_IsTheApplicationsOwn()
        => await ui.RunAsync(async () =>
        {
            await Create().ConfirmDiscardAsync();

            ContentDialog dialog = Assert.IsType<ContentDialog>(_dialogs.Shown);
            Assert.Equal("title", dialog.Title);
            Assert.Equal("body", Assert.IsType<TextBlock>(dialog.Content).Text);
            Assert.Equal("discard", dialog.PrimaryButtonText);
            Assert.Equal("keep", dialog.CloseButtonText);
            AssertIsAWarning(dialog);
        });

    private static void AssertIsAWarning(ContentDialog dialog)
    {
        Assert.Equal(DefaultButton.Close, dialog.DefaultButton);
        Assert.NotNull(dialog.IconData);
        Assert.NotNull(dialog.IconBrush);
        Assert.Same(ThemeBrushes.Find(ThemeBrushes.Warning), dialog.IconBrush);
    }

    private static IEnumerable<string> Texts(Panel panel)
        => panel.Children.SelectMany(child => child switch
        {
            Panel inner => Texts(inner),
            TextBlock text => [text.Text ?? string.Empty],
            _ => [],
        });

    private ConfirmationService Create() => new(_dialogs, _discard);
}
