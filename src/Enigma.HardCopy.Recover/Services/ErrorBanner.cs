using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.Recover.Resources;
using Enigma.HardCopy.UI;
using Enigma.HardCopy.UI.Services;

namespace Enigma.HardCopy.Recover.Services;

/// <summary>
/// The safety net's <see cref="IErrorDialog"/> on a phone: one error in the banner, rather than a dialog with details.
/// </summary>
/// <remarks>
/// <para>
/// The desktop application shows an exception's details to be copied into a bug report. A phone has neither the room
/// nor a use for a stack trace, and what matters to someone in the middle of a scan is that the app is still running and
/// the codes are still there — so that is all the banner says.
/// </para>
/// <para>
/// A banner needs a view to appear on. Until the first one is on screen (<see cref="ViewReady"/>), an error waits.
/// </para>
/// </remarks>
internal sealed class ErrorBanner : IErrorDialog
{
    private readonly INotificationService _notifications;

    private bool _viewReady;

    /// <summary>Initializes a new instance of the <see cref="ErrorBanner"/> class.</summary>
    /// <param name="notifications">Shows the banner.</param>
    /// <exception cref="ArgumentNullException"><paramref name="notifications"/> is <see langword="null"/>.</exception>
    public ErrorBanner(INotificationService notifications)
    {
        ArgumentNullException.ThrowIfNull(notifications);

        _notifications = notifications;
    }

    /// <inheritdoc/>
    public event EventHandler? Available;

    /// <summary>Says that a view is on screen, and lets an error that waited for it be shown.</summary>
    public void ViewReady()
    {
        _viewReady = true;
        Available?.Invoke(this, EventArgs.Empty);
    }

    /// <inheritdoc/>
    public bool IsAvailable() => _viewReady;

    /// <inheritdoc/>
    /// <remarks>Completes at once: a banner is not a question, and nothing waits for it to be dismissed.</remarks>
    public Task ShowAsync(UnhandledErrorBatch batch, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(batch);
        cancellationToken.ThrowIfCancellationRequested();

        _notifications.Publish(StatusMessage.Error(Strings.UnhandledError));

        return Task.CompletedTask;
    }
}
