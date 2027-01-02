using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Raw;
using Avalonia.VisualTree;
using Enigma.Avalonia.Desktop.Controls.Editors;
using Avalonia.Layout;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.Desktop.Settings;
using Enigma.HardCopy.Desktop.UnitTests.TestDoubles;
using Enigma.HardCopy.Desktop.ViewModels;
using Enigma.HardCopy.Desktop.Views;
using Enigma.HardCopy.TestSupport;
using Microsoft.Extensions.Logging.Abstractions;
using SkiaSharp;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests.Views;

/// <summary>
/// The three pages, drawn over their real ViewModels: what a user sees in the states that matter.
/// </summary>
public sealed class PageViewTests(HeadlessAvaloniaFixture<TestApp> ui)
{
    private readonly FakeFileDialogService _dialogs = new();
    private readonly FakeConfirmationService _confirmations = new();

    // Two hashes are compared character by character. Every font of the list missing is no fault of the application's.
    [Fact]
    public async Task AHash_IsDrawnInAFixedPitch()
    {
        IEnumerable<string> installed = SKFontManager.Default.FontFamilies;
        await ui.RunAsync(async () =>
        {
            TextBlock narrow = new() { Text = "iiii", Classes = { "mono" } };
            TextBlock wide = new() { Text = "WWWW", Classes = { "mono" } };
            TextBox details = new() { Classes = { "mono" } };
            Window window = await new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Children = { narrow, wide, details },
            }.ShowAsync();
            Assert.SkipUnless(narrow.FontFamily.FamilyNames.Intersect(installed).Any(), "No fixed-pitch font of ours is installed.");

            Assert.Equal(wide.Bounds.Width, narrow.Bounds.Width, tolerance: 0.5);
            Assert.Equal(narrow.FontFamily, details.FontFamily);
            window.Close();
        });
    }

    [Fact]
    public async Task TheBackupPage_ShowsTheChosenFile()
        => await ui.RunAsync(async () =>
        {
            BackupViewModel viewModel = new(
                new BackupPdfBuilder(
                    new BackupEncoder(new FixedBackupIdGenerator(BackupFixtures.BackupId), TimeProvider.System),
                    new FakePdfComposer()),
                _dialogs,
                NullLogger<BackupViewModel>.Instance,
                Interaction());
            Window window = await new BackupView { DataContext = viewModel }.ShowAsync();
            Assert.True(window.CountColours() > 1);
            Assert.Contains(Strings.BackupNoFileChosen, window.VisibleTexts());

            _dialogs.FileToBackUp = new FakePickedFile("secret.key", [1, 2, 3]);
            await viewModel.ChooseFileCommand.ExecuteAsync(null);
            await window.SettleAsync();

            IReadOnlyList<string> texts = window.VisibleTexts();
            Assert.DoesNotContain(Strings.BackupNoFileChosen, texts);
            Assert.Contains("secret.key", texts);
            Assert.Contains(viewModel.Sha256Hex, texts);
            Assert.Contains(viewModel.EstimateText, texts);
            window.Close();
        });

    [Fact]
    public async Task TheRecoveryPage_ShowsProgress_AndAsksAboutAConflict()
        => await ui.RunAsync(async () =>
        {
            EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(2_000));
            RecoverViewModel viewModel = Recovery();
            Window window = await new RecoverView { DataContext = viewModel }.ShowAsync();
            Assert.True(window.CountColours() > 1);
            Assert.Contains(Strings.RecoverNothingYet, window.VisibleTexts());

            Add(viewModel, backup.Codes[1]);
            Add(viewModel, BackupFixtures.Renumber(backup.Codes[2], 1, backup.Codes.Count - 1));
            await window.SettleAsync();

            IReadOnlyList<string> texts = window.VisibleTexts();
            Assert.DoesNotContain(Strings.RecoverNothingYet, texts);
            Assert.Contains(backup.BackupId, texts);
            Assert.Contains(viewModel.Progress.CodesText, texts);
            Assert.Contains(viewModel.Progress.MissingText, texts);
            Assert.Contains(viewModel.ConflictText, texts);

            viewModel.KeepFirstCodeCommand.Execute(null);
            await window.SettleAsync();
            Assert.DoesNotContain(Strings.RecoverConflictUseNew, window.VisibleTexts());
            window.Close();
        });

    // The way out of a failed check exists only while there is such a file.
    [Fact]
    public async Task TheRecoveryPage_OffersToSaveAnyway_OnlyAfterAMismatch()
        => await ui.RunAsync(async () =>
        {
            EncodedBackup backup = await BackupFixtures.EncodeAsync([1, 2, 3]);
            RecoverViewModel viewModel = Recovery();
            Window window = await new RecoverView { DataContext = viewModel }.ShowAsync();
            Assert.DoesNotContain(Strings.RecoverSaveAnyway, window.VisibleTexts());

            Add(viewModel, backup.Codes[1]);
            Add(viewModel, BackupFixtures.MetadataCodeWith(backup, backup.Metadata with { Sha256Hex = new string('0', 64) }));
            await viewModel.AssembleCommand.ExecuteAsync(null);
            await window.SettleAsync();

            Assert.Contains(Strings.RecoverSaveAnyway, window.VisibleTexts());
            window.Close();
        });

    // Three places where there is no card, only the page itself: a user aims at the page.
    [Theory]
    [InlineData(200, 100)]
    [InlineData(500, 400)]
    [InlineData(5, 5)]
    public async Task ImagesDroppedOnTheRecoveryPage_AreImported(double x, double y)
        => await ui.RunAsync(async () =>
        {
            EncodedBackup backup = await BackupFixtures.EncodeAsync([1, 2, 3]);
            RecoverViewModel viewModel = Recovery();
            Window window = await new RecoverView { DataContext = viewModel }.ShowAsync();
            DataTransfer dropped = new();
            dropped.Add(DataTransferItem.CreateFile(
                new FakeStorageFile("page.png", QrRenderer.Render(backup.Codes[0]).Png).File));

            Point place = new(x, y);
            window.DragDrop(place, RawDragEventType.DragEnter, dropped, DragDropEffects.Copy);
            window.DragDrop(place, RawDragEventType.Drop, dropped, DragDropEffects.Copy);
            Task import = Assert.IsAssignableFrom<Task>(viewModel.ImportFilesCommand.ExecutionTask);
            await import;

            Assert.True(viewModel.Progress.HasMetadata);
            window.Close();
        });

    // A code is one line, far longer than the box: it has to wrap, its end has to be in reach, and so does the button under
    // the text.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ALongPaste_ScrollsInTheCodeBox_AboveItsButton(bool focused)
        => await ui.RunAsync(async () =>
        {
            RecoverViewModel viewModel = Recovery();
            Window window = await new RecoverView { DataContext = viewModel }.ShowAsync();
            MultiLineTextEditor box = window.GetVisualDescendants().OfType<MultiLineTextEditor>().Single();
            if (focused)
            {
                box.Focus();
            }

            viewModel.ManualEntry = new string('A', 4_000);
            await window.SettleAsync();

            Border frame = box.GetVisualDescendants().OfType<Border>().Single(border => border.Name == "PART_Border");
            ScrollViewer text = box.GetVisualDescendants().OfType<ScrollViewer>().Single();
            Button add = box.GetVisualDescendants().OfType<Button>().Single(button => button.Command == viewModel.AddCodesCommand);
            Assert.Equal(focused ? 200 : 198, frame.Bounds.Height);
            Assert.True(text.Extent.Height > text.Viewport.Height, "There is nothing to scroll.");
            Assert.Equal(text.Viewport.Width, text.Extent.Width, 1.0);
            Assert.InRange(Bottom(text), 0, Top(add));
            Assert.InRange(Bottom(add), 0, Bottom(frame));
            Assert.InRange(Bottom(frame), 0, box.Bounds.Height);

            text.ScrollToEnd();
            await window.SettleAsync();
            Assert.Equal(text.Extent.Height, text.Offset.Y + text.Viewport.Height, 1.0);
            window.Close();

            double Top(Visual part) => part.TranslatePoint(default, box)!.Value.Y;
            double Bottom(Visual part) => Top(part) + part.Bounds.Height;
        });

    // Codes come from elsewhere, so pasting with the mouse is the way in.
    [Fact]
    public async Task TheCodeBox_HasTheMenuOfEveryTextBox_OnARightClick()
        => await ui.RunAsync(async () =>
        {
            Window window = await new RecoverView { DataContext = Recovery() }.ShowAsync();
            MultiLineTextEditor box = window.GetVisualDescendants().OfType<MultiLineTextEditor>().Single();
            Point place = box.TranslatePoint(new Point(40, 60), window)!.Value;

            window.MouseDown(place, MouseButton.Right);
            window.MouseUp(place, MouseButton.Right);
            await window.SettleAsync();

            Assert.NotNull(box.ContextFlyout);
            Assert.True(box.ContextFlyout.IsOpen);
            box.ContextFlyout.Hide();
            window.Close();
        });

    [Fact]
    public async Task TheSettingsPage_OffersTheThemes()
        => await ui.RunAsync(async () =>
        {
            SettingsViewModel viewModel = new(new FakeThemeService(), new CurrentSettings(new FakeAppSettingsStore()), new FakeAboutDialogService());

            Window window = await new SettingsView { DataContext = viewModel }.ShowAsync();

            Assert.True(window.CountColours() > 1);
            Assert.Contains(viewModel.SelectedTheme.Label, window.VisibleTexts());
            window.Close();
        });

    private static void Add(RecoverViewModel viewModel, string code)
    {
        viewModel.ManualEntry = code;
        viewModel.AddCodesCommand.Execute(null);
    }

    private PageInteraction Interaction() => new(new FakeProgressOverlay(), new FakeNotificationService(), _confirmations);

    private RecoverViewModel Recovery() => new(
        _dialogs,
        NullLogger<RecoverViewModel>.Instance,
        RecoverViewModelFixtures.Progress(),
        RecoverViewModelFixtures.Writer(_dialogs, _confirmations),
        Interaction());
}
