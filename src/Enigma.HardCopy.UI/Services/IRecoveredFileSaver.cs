using System.Threading;
using System.Threading.Tasks;

namespace Enigma.HardCopy.UI.Services;

/// <summary>
/// Asks the user where the recovered file goes.
/// </summary>
public interface IRecoveredFileSaver
{
    /// <summary>
    /// Shows the system's save picker — on Android, the document picker that offers the phone's storage, Google
    /// Drive and every other installed document provider.
    /// </summary>
    /// <param name="suggestedFileName">The name the backup recorded, offered as the default.</param>
    /// <param name="cancellationToken">A token that keeps the dialog from being shown. One that is open stays.</param>
    /// <returns>The chosen destination, or <see langword="null"/> when the user backed out.</returns>
    Task<ISaveTarget?> ChooseDestinationAsync(string suggestedFileName, CancellationToken cancellationToken = default);
}
