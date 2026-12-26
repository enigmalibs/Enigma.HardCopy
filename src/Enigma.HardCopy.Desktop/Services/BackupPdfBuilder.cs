using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;

namespace Enigma.HardCopy.Desktop.Services;

/// <summary>
/// The <see cref="IBackupPdfBuilder"/> over Core's encoder and composer.
/// </summary>
/// <remarks>
/// Both are CPU-bound, and Core leaves the choice of thread to its caller: each runs on a background task of its own,
/// with the stage reported in between.
/// </remarks>
internal sealed class BackupPdfBuilder : IBackupPdfBuilder
{
    private readonly IBackupEncoder _encoder;
    private readonly IPdfComposer _composer;

    /// <summary>Initializes a new instance of the <see cref="BackupPdfBuilder"/> class.</summary>
    /// <param name="encoder">Turns the file into code strings.</param>
    /// <param name="composer">Turns those codes into the printable PDF.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public BackupPdfBuilder(IBackupEncoder encoder, IPdfComposer composer)
    {
        ArgumentNullException.ThrowIfNull(encoder);
        ArgumentNullException.ThrowIfNull(composer);

        _encoder = encoder;
        _composer = composer;
    }

    /// <inheritdoc/>
    public async Task<BackupPdf> BuildAsync(
        byte[] content,
        string fileName,
        EncodeOptions options,
        Action<BackupStage> reportStage,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentNullException.ThrowIfNull(fileName);
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(reportStage);

        reportStage(BackupStage.Encoding);
        EncodedBackup backup = await Task.Run(
            async () =>
            {
                using MemoryStream stream = new(content, writable: false);

                return await _encoder.EncodeAsync(stream, fileName, options, cancellationToken);
            },
            cancellationToken);

        reportStage(BackupStage.Composing);

        return await Task.Run(
            () => new BackupPdf(
                _composer.Compose(backup, PdfOptions.Default, cancellationToken),
                backup.Codes.Count,
                PageLayout.ForBackup(backup, PdfOptions.Default).PageCount),
            cancellationToken);
    }
}
