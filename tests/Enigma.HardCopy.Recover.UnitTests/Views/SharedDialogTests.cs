using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.VisualTree;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Services;
using Xunit;

namespace Enigma.HardCopy.Recover.UnitTests.Views;

/// <summary>
/// The dialogs the shared library builds in code: they are formatted by classes this application has to include.
/// </summary>
public sealed class SharedDialogTests(HeadlessAvaloniaFixture<TestApp> ui)
{
    [Fact]
    public async Task TheUnverifiedSaveQuestion_ShowsItsHashesAsThePagesDo()
        => await ui.RunAsync(async () =>
        {
            const string expected = "0123456789abcdef";
            const string actual = "fedcba9876543210";
            FakeContentDialogService dialogs = new();
            ConfirmationService questions = new(dialogs, new DiscardQuestion
            {
                Title = "title",
                Body = "body",
                ConfirmText = "discard",
                CancelText = "keep",
            });

            await questions.ConfirmUnverifiedSaveAsync(expected, actual, TestContext.Current.CancellationToken);
            Control content = Assert.IsType<Control>(dialogs.Shown?.Content, exactMatch: false);
            dialogs.Shown.Content = null;
            Window window = await content.ShowAsync();

            SelectableTextBlock[] hashes = [.. content.GetVisualDescendants().OfType<SelectableTextBlock>()];
            Assert.Equal([expected, actual], hashes.Select(hash => hash.Text));
            Assert.True(content.TryFindResource("MonospaceFontFamily", out object? fixedPitch));
            Assert.All(hashes, hash => Assert.Equal(fixedPitch, hash.FontFamily));
            Assert.Equal(
                hashes.Length,
                content.GetVisualDescendants().OfType<TextBlock>().Count(text => text.FontWeight is FontWeight.SemiBold));
            window.Close();
        });
}
