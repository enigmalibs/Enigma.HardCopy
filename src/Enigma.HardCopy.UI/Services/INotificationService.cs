namespace Enigma.HardCopy.UI.Services;

/// <summary>
/// Where an outcome goes to be seen: one banner over the whole window or across the top of the phone's screen, at
/// the severity the outcome carries.
/// </summary>
/// <remarks>
/// Used for what the user must not miss. What builds up over time does <b>not</b> come here — the desktop
/// application's activity log, the missing codes, the steady drip of codes the phone accepts: a one-line bar cannot
/// carry a list, and a banner per code would bury the one banner that matters.
/// </remarks>
public interface INotificationService
{
    /// <summary>Shows one outcome, replacing whatever banner was up.</summary>
    /// <param name="message">The outcome, already localized and formatted.</param>
    /// <remarks>
    /// Returns as soon as the banner has been asked for. It deliberately does not wait for the banner to be
    /// dismissed: the underlying control completes only on dismissal, and the operation that produced the
    /// outcome is over.
    /// </remarks>
    void Publish(StatusMessage message);
}
