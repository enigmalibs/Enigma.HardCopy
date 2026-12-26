using System.Threading;
using System.Threading.Tasks;

namespace Enigma.HardCopy.UI.Services;

/// <summary>
/// The two questions both applications stop to ask before doing something they cannot take back.
/// </summary>
/// <remarks>
/// Both are deliberately narrow methods rather than one general "ask the user" call: the wording, the icon and
/// the button labels of a confirmation are part of the decision being guarded, not a parameter of it, and
/// keeping them here is what lets a ViewModel ask the question without naming a dialog.
/// </remarks>
public interface IConfirmationService
{
    /// <summary>
    /// Asks whether to write bytes whose SHA-256 does not match the one the backup recorded — the one
    /// irreversible thing either application will do against its own advice.
    /// </summary>
    /// <param name="expectedSha256">The hash recorded in the backup, lower-case hexadecimal.</param>
    /// <param name="actualSha256">The hash the rebuilt bytes actually have, lower-case hexadecimal.</param>
    /// <param name="cancellationToken">A token that keeps the question from being asked, or takes it down again.</param>
    /// <returns><see langword="true"/> only if the user explicitly agreed.</returns>
    Task<bool> ConfirmUnverifiedSaveAsync(
        string expectedSha256,
        string actualSha256,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Asks whether to throw away the codes read so far, in the words of the application asking
    /// (<see cref="DiscardQuestion"/>).
    /// </summary>
    /// <param name="cancellationToken">A token that keeps the question from being asked, or takes it down again.</param>
    /// <returns><see langword="true"/> only if the user explicitly agreed.</returns>
    Task<bool> ConfirmDiscardAsync(CancellationToken cancellationToken = default);
}
