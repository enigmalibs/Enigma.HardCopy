using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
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

            Assert.Equal(agreed, await Create().ConfirmUnverifiedSaveAsync("aaa", "bbb", TestContext.Current.CancellationToken));
            Assert.Equal(agreed, await Create().ConfirmDiscardAsync(TestContext.Current.CancellationToken));
        });

    [Fact]
    public async Task ACancelledQuestion_IsNotAsked()
        => await ui.RunAsync(async () =>
        {
            CancellationToken cancelled = new(canceled: true);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => Create().ConfirmUnverifiedSaveAsync("aaa", "bbb", cancelled));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Create().ConfirmDiscardAsync(cancelled));

            Assert.Null(_dialogs.Shown);
        });

    // Against the library's own dialog: what closing it from code does is the library's to say.
    [Fact]
    public async Task AnOpenQuestion_IsTakenDown_AndTheNextOneIsNotHarmed()
        => await ui.RunAsync(async () =>
        {
            ContentDialog host = new();
            ContentDialogService dialogs = new();
            dialogs.RegisterHost(host);
            Window window = await new Panel { Children = { host } }.ShowAsync();
            ConfirmationService questions = new(dialogs, _discard);
            using CancellationTokenSource cancellation = new();

            Task<bool> first = questions.ConfirmDiscardAsync(cancellation.Token);
            await window.SettleAsync();
            Assert.True(host.IsOpen);
            await cancellation.CancelAsync();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
            Assert.False(host.IsOpen);

            Task<bool> second = questions.ConfirmDiscardAsync(TestContext.Current.CancellationToken);
            await window.SettleAsync();
            Assert.True(host.IsOpen);
            await dialogs.HideAsync();
            Assert.False(await second);
            window.Close();
        });

    [Fact]
    public async Task ACancellationThatComesTooLate_LeavesTheNextQuestionOpen()
        => await ui.RunAsync(async () =>
        {
            ContentDialog host = new();
            ContentDialogService dialogs = new();
            dialogs.RegisterHost(host);
            Window window = await new Panel { Children = { host } }.ShowAsync();
            ConfirmationService questions = new(dialogs, _discard);
            using CancellationTokenSource cancellation = new();
            Task<bool> first = questions.ConfirmDiscardAsync(cancellation.Token);
            await window.SettleAsync();

            // Nothing is awaited in between: closing from code is queued, and the user's own answer comes first.
            cancellation.Cancel();
            Task answered = dialogs.HideAsync();
            Task<bool> second = questions.ConfirmDiscardAsync(TestContext.Current.CancellationToken);
            await window.SettleAsync();

            Assert.True(answered.IsCompleted);
            Assert.True(first.IsCanceled);
            Assert.True(host.IsOpen);
            await dialogs.HideAsync();
            Assert.False(await second);
            window.Close();
        });

    // Dialogs share one host and take turns, so the one that is given up is not always the one on screen.
    [Fact]
    public async Task AQuestionCancelledBeforeItsTurn_IsNeverShown_AndLeavesTheOneOnScreen()
        => await ui.RunAsync(async () =>
        {
            ContentDialog host = new();
            ContentDialogService dialogs = new();
            dialogs.RegisterHost(host);
            Window window = await new Panel { Children = { host } }.ShowAsync();
            ConfirmationService questions = new(dialogs, _discard);
            using CancellationTokenSource cancellation = new();
            Task<bool> onScreen = questions.ConfirmDiscardAsync(TestContext.Current.CancellationToken);
            Task<bool> waiting = questions.ConfirmUnverifiedSaveAsync("aaa", "bbb", cancellation.Token);
            await window.SettleAsync();

            await cancellation.CancelAsync();
            await window.SettleAsync();

            Assert.True(host.IsOpen);
            Assert.Equal("title", host.Title);
            Assert.False(onScreen.IsCompleted);
            await dialogs.HideAsync();
            Assert.False(await onScreen);
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
            await window.SettleAsync();
            Assert.False(host.IsOpen);
            window.Close();
        });

    // Enter presses the button that has the focus, so the focus has to be on the answer that loses nothing.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Enter_GivesTheSafeAnswer(bool unverifiedSave)
        => await ui.RunAsync(async () =>
        {
            ContentDialog host = new();
            ContentDialogService dialogs = new();
            dialogs.RegisterHost(host);
            Window window = await new Panel { Children = { host } }.ShowAsync();
            ConfirmationService questions = new(dialogs, _discard);

            Task<bool> question = unverifiedSave
                ? questions.ConfirmUnverifiedSaveAsync("aaa", "bbb", TestContext.Current.CancellationToken)
                : questions.ConfirmDiscardAsync(TestContext.Current.CancellationToken);
            await window.SettleAsync();

            Button focused = Assert.IsType<Button>(window.FocusManager?.GetFocusedElement());
            Assert.Equal("PART_CloseButton", focused.Name);
            window.KeyPressQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            window.KeyReleaseQwerty(PhysicalKey.Enter, RawInputModifiers.None);
            await window.SettleAsync();

            Assert.False(host.IsOpen);
            Assert.False(await question);
            window.Close();
        });

    [Fact]
    public async Task TheUnverifiedSave_NamesBothHashes_AndOffersTheSafeAnswerFirst()
        => await ui.RunAsync(async () =>
        {
            await Create().ConfirmUnverifiedSaveAsync("recorded-hash", "rebuilt-hash", TestContext.Current.CancellationToken);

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
            await Create().ConfirmDiscardAsync(TestContext.Current.CancellationToken);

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
