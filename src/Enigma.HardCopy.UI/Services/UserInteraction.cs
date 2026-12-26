using System;
using System.Threading;
using System.Threading.Tasks;

namespace Enigma.HardCopy.UI.Services;

/// <summary>
/// The <see cref="IUserInteraction"/> over the notification and confirmation services.
/// </summary>
public class UserInteraction : IUserInteraction
{
    private readonly INotificationService _notifications;
    private readonly IConfirmationService _confirmations;

    /// <summary>Initializes a new instance of the <see cref="UserInteraction"/> class.</summary>
    /// <param name="notifications">Carries each outcome to the info bar.</param>
    /// <param name="confirmations">Asks the questions.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public UserInteraction(INotificationService notifications, IConfirmationService confirmations)
    {
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(confirmations);

        _notifications = notifications;
        _confirmations = confirmations;
    }

    /// <inheritdoc/>
    public void Publish(StatusMessage message) => _notifications.Publish(message);

    /// <inheritdoc/>
    public Task<bool> ConfirmDiscardAsync(CancellationToken cancellationToken = default)
        => _confirmations.ConfirmDiscardAsync(cancellationToken);
}
