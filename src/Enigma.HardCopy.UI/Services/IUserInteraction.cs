using System.Threading;
using System.Threading.Tasks;

namespace Enigma.HardCopy.UI.Services;

/// <summary>
/// What a page has to say to the user, and the one thing it has to ask them.
/// </summary>
/// <remarks>
/// One collaborator for a ViewModel in place of one service per kind of dialog. The services behind it stay as they are,
/// for the classes that need just one of them.
/// </remarks>
public interface IUserInteraction
{
    /// <summary>Shows an outcome in the info bar.</summary>
    /// <param name="message">The outcome.</param>
    void Publish(StatusMessage message);

    /// <summary>Asks before the codes read so far are thrown away.</summary>
    /// <param name="cancellationToken">A token that keeps the question from being asked, or takes it down again.</param>
    /// <returns>Whether the user agreed. A dismissed question is a refusal.</returns>
    Task<bool> ConfirmDiscardAsync(CancellationToken cancellationToken = default);
}
