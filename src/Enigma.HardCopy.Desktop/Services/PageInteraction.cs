using System;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using Enigma.HardCopy.UI.Services;

namespace Enigma.HardCopy.Desktop.Services;

/// <summary>
/// The <see cref="IPageInteraction"/> over the overlay, notification and confirmation services.
/// </summary>
internal sealed class PageInteraction : UserInteraction, IPageInteraction
{
    private readonly IProgressOverlay _overlay;

    /// <summary>Initializes a new instance of the <see cref="PageInteraction"/> class.</summary>
    /// <param name="overlay">The modal card.</param>
    /// <param name="notifications">Carries each outcome to the info bar.</param>
    /// <param name="confirmations">Asks the questions.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public PageInteraction(
        IProgressOverlay overlay,
        INotificationService notifications,
        IConfirmationService confirmations)
        : base(notifications, confirmations)
    {
        ArgumentNullException.ThrowIfNull(overlay);

        _overlay = overlay;
    }

    /// <inheritdoc/>
    public async Task RunBehindCardAsync(
        string title,
        Func<Task> work,
        ICommand? cancelCommand = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(work);

        await _overlay.ShowAsync(title, cancelCommand, cancellationToken);
        try
        {
            await work();
        }
        finally
        {
            // Without the token: whatever happened, the card has to go.
            await _overlay.HideAsync(CancellationToken.None);
        }
    }

    /// <inheritdoc/>
    public void ReportStage(string stage) => _overlay.Update(stage);
}
