using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.UI.Services;

namespace Enigma.HardCopy.Desktop.Services;

/// <summary>
/// Asks the user for a file to read or a place to write, through the platform's own dialogs.
/// </summary>
/// <remarks>
/// A cancelled token keeps a dialog from being shown, and no more: no platform lets a program close the picker it has
/// opened. The user dismisses that one, which is reported as <see langword="null"/> or an empty list. Where a
/// recovered file goes is asked through <see cref="IRecoveredFileSaver"/>, which the recovery app has too.
/// </remarks>
public interface IFileDialogService
{
    /// <summary>Asks for the file to back up.</summary>
    /// <param name="cancellationToken">A token that keeps the dialog from being shown. One that is open stays.</param>
    /// <returns>The chosen file, or <see langword="null"/> if the user dismissed the dialog.</returns>
    Task<IPickedFile?> ChooseFileToBackUpAsync(CancellationToken cancellationToken = default);

    /// <summary>Asks for the scanned or photographed pages to import.</summary>
    /// <param name="cancellationToken">A token that keeps the dialog from being shown. One that is open stays.</param>
    /// <returns>The chosen images, or an empty list if the user dismissed the dialog.</returns>
    Task<IReadOnlyList<IPickedFile>> ChooseImagesAsync(CancellationToken cancellationToken = default);

    /// <summary>Asks where to write the backup PDF.</summary>
    /// <param name="suggestedFileName">The name to offer in the dialog.</param>
    /// <param name="cancellationToken">A token that keeps the dialog from being shown. One that is open stays.</param>
    /// <returns>The chosen destination, or <see langword="null"/> if the user dismissed the dialog.</returns>
    Task<ISaveTarget?> ChoosePdfDestinationAsync(string suggestedFileName, CancellationToken cancellationToken = default);
}
