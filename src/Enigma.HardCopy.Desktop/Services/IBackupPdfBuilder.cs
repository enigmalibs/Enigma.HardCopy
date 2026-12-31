using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;

namespace Enigma.HardCopy.Desktop.Services;

/// <summary>
/// Turns a file into the PDF that backs it up, without blocking the UI thread.
/// </summary>
public interface IBackupPdfBuilder
{
    /// <summary>Encodes the file and composes its PDF, in memory.</summary>
    /// <param name="content">The file's bytes.</param>
    /// <param name="fileName">The file's name, recorded so that a recovery can restore it.</param>
    /// <param name="options">How densely the codes are packed.</param>
    /// <param name="reportStage">Told each stage as it starts, on the caller's own thread.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>The PDF.</returns>
    /// <exception cref="ArgumentNullException">A required argument is <see langword="null"/>.</exception>
    /// <exception cref="BackupTooLargeException">The file needs more codes than one backup holds.</exception>
    /// <exception cref="TooManyPagesException">The backup needs more pages than are composed.</exception>
    /// <exception cref="UnreadableCodeException">A QR symbol does not read back as its code.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    Task<BackupPdf> BuildAsync(
        byte[] content,
        string fileName,
        EncodeOptions options,
        Action<BackupStage> reportStage,
        CancellationToken cancellationToken = default);
}
