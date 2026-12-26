using System;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Media;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;
using Enigma.HardCopy.UI.Resources;

namespace Enigma.HardCopy.UI.Services;

/// <summary>
/// The <see cref="IConfirmationService"/> backed by the control library's <c>ContentDialog</c>.
/// </summary>
/// <remarks>
/// <para>
/// <b>Neither dialog may ever carry code text.</b> A <c>ContentDialog</c> keeps its content until the next one
/// is shown, so anything put in it outlives the question; the codes are the secret both applications exist to
/// protect. Both confirmations therefore carry prose and hashes only.
/// </para>
/// <para>
/// Only <see cref="DialogResult.Primary"/> counts as agreement. Dismissing with <c>Escape</c>, the back gesture or
/// a click on the scrim yields <see cref="DialogResult.None"/> — not <see cref="DialogResult.Close"/> — so anything other
/// than an explicit press of the primary button leaves the guarded action undone.
/// </para>
/// </remarks>
public sealed class ConfirmationService : IConfirmationService
{
    private readonly IContentDialogService _dialogs;
    private readonly DiscardQuestion _discard;

    /// <summary>Initializes a new instance of the <see cref="ConfirmationService"/> class.</summary>
    /// <param name="dialogs">The library's dialog service, whose host the application registered at startup.</param>
    /// <param name="discard">How this application words the question before discarding codes.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public ConfirmationService(IContentDialogService dialogs, DiscardQuestion discard)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(discard);

        _dialogs = dialogs;
        _discard = discard;
    }

    /// <inheritdoc/>
    public async Task<bool> ConfirmUnverifiedSaveAsync(
        string expectedSha256,
        string actualSha256,
        CancellationToken cancellationToken = default)
    {
        Control content = BuildUnverifiedSaveContent(expectedSha256, actualSha256);

        DialogResult result = await _dialogs.ShowAsync(dialog =>
        {
            dialog.Title = UiStrings.ConfirmUnverifiedSaveTitle;
            dialog.IconData = DialogIcons.UnverifiedSave;
            dialog.IconBrush = ThemeBrushes.Find(ThemeBrushes.Warning);
            dialog.Content = content;
            dialog.PrimaryButtonText = UiStrings.ConfirmUnverifiedSaveConfirm;
            dialog.CloseButtonText = UiStrings.ConfirmUnverifiedSaveCancel;

            // Declares intent only — the control has no Enter handling — but it is the right intent: the
            // safe answer is the one a hurried user should land on.
            dialog.DefaultButton = DefaultButton.Close;
        }, cancellationToken);

        return result == DialogResult.Primary;
    }

    /// <inheritdoc/>
    public async Task<bool> ConfirmDiscardAsync(CancellationToken cancellationToken = default)
    {
        DialogResult result = await _dialogs.ShowAsync(dialog =>
        {
            dialog.Title = _discard.Title;
            dialog.IconData = DialogIcons.Discard;
            dialog.IconBrush = ThemeBrushes.Find(ThemeBrushes.Warning);
            dialog.Content = new TextBlock
            {
                Text = _discard.Body,
                TextWrapping = TextWrapping.Wrap,
            };
            dialog.PrimaryButtonText = _discard.ConfirmText;
            dialog.CloseButtonText = _discard.CancelText;
            dialog.DefaultButton = DefaultButton.Close;
        }, cancellationToken);

        return result == DialogResult.Primary;
    }

    /// <summary>The prose, then the two hashes side by side — which is the whole point of asking.</summary>
    /// <param name="expectedSha256">The hash recorded in the backup.</param>
    /// <param name="actualSha256">The hash the rebuilt bytes actually have.</param>
    /// <returns>The dialog's content.</returns>
    private static Control BuildUnverifiedSaveContent(string expectedSha256, string actualSha256)
    {
        StackPanel panel = new() { Spacing = 12 };

        panel.Children.Add(new TextBlock
        {
            Text = UiStrings.ConfirmUnverifiedSaveBody,
            TextWrapping = TextWrapping.Wrap,
        });
        panel.Children.Add(HashRow(UiStrings.ConfirmUnverifiedSaveExpectedLabel, expectedSha256));
        panel.Children.Add(HashRow(UiStrings.ConfirmUnverifiedSaveActualLabel, actualSha256));

        return panel;
    }

    /// <summary>One labelled hash, set in the same fixed pitch the pages use for one.</summary>
    /// <param name="label">What the hash is.</param>
    /// <param name="hash">The hash itself.</param>
    /// <returns>The row.</returns>
    private static Control HashRow(string label, string hash)
    {
        TextBlock caption = new() { Text = label };
        caption.Classes.Add("field");

        // Selectable, so a user can copy it into a terminal and check for themselves.
        SelectableTextBlock value = new() { Text = hash, TextWrapping = TextWrapping.Wrap };
        value.Classes.Add("value");
        value.Classes.Add("mono");

        StackPanel row = new() { Spacing = 2 };
        row.Children.Add(caption);
        row.Children.Add(value);

        return row;
    }
}
