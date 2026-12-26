using System;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.ContentDialog;
using Enigma.Avalonia.Desktop.Services;

namespace Enigma.HardCopy.TestSupport;

/// <summary>
/// The control library's dialog service without a window: it configures a real dialog, keeps it, and answers at once.
/// </summary>
public sealed class FakeContentDialogService : IContentDialogService
{
    /// <summary>Gets or sets how the user leaves the dialog.</summary>
    public DialogResult Answer { get; set; }

    /// <summary>Gets the dialog as it was last shown, or <see langword="null"/> before the first.</summary>
    public ContentDialog? Shown { get; private set; }

    /// <inheritdoc/>
    public void RegisterHost(ContentDialog dialog) => throw new NotSupportedException("The window's business.");

    /// <inheritdoc/>
    public Task<DialogResult> ShowMessageAsync(string title, string message, string closeButtonText = "OK")
        => throw new NotSupportedException("Not used by the applications.");

    /// <inheritdoc/>
    public Task<DialogResult> ShowAsync(Action<ContentDialog> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        ContentDialog dialog = new();
        configure(dialog);
        Shown = dialog;

        return Task.FromResult(Answer);
    }

    /// <inheritdoc/>
    public Task HideAsync() => Task.CompletedTask;
}
