using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;
using Microsoft.Extensions.Logging;

namespace Enigma.HardCopy.UI.Services;

/// <summary>
/// An <see cref="ISaveTarget"/> over one of Avalonia's storage files.
/// </summary>
/// <remarks>
/// Every file is read back once it is written. On a phone the stream belongs to whichever document provider the user
/// chose, and one that takes the bytes without an error has not thereby kept them, or kept only them.
/// </remarks>
public sealed class StorageProviderSaveTarget : ISaveTarget
{
    /// <summary>How much is read back at a time.</summary>
    private const int CheckBufferSize = 81920;

    private readonly IStorageFile _file;
    private readonly ILogger<StorageProviderSaveTarget> _logger;

    /// <summary>Initializes a new instance of the <see cref="StorageProviderSaveTarget"/> class.</summary>
    /// <param name="file">The file the user chose — on Android, a document provider's URI.</param>
    /// <param name="logger">Records a partly written file that could not be deleted; never its name.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public StorageProviderSaveTarget(IStorageFile file, ILogger<StorageProviderSaveTarget> logger)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(logger);

        _file = file;
        _logger = logger;
    }

    /// <inheritdoc/>
    public string Name => _file.Name;

    /// <inheritdoc/>
    public string Location => _file.TryGetLocalPath() ?? _file.Name;

    /// <inheritdoc/>
    public async Task WriteAllBytesAsync(byte[] content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        // Checked while whatever is at the destination is still whole: opening it for writing already empties it.
        cancellationToken.ThrowIfCancellationRequested();

        Stream stream = await _file.OpenWriteAsync();
        try
        {
            await using (stream)
            {
                // Overwriting an existing file has to shorten it too. Whether a write stream opens truncated is not
                // documented, and is up to the provider on a phone. A backup or a recovered key file left with a
                // previous, longer file's tail glued to its end would be corrupt while still looking like a success.
                // One that cannot seek is left to the check below.
                if (stream.CanSeek)
                {
                    stream.SetLength(0);
                }

                await stream.WriteAsync(content, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            await CheckAsync(content, cancellationToken);
        }
        catch (Exception ex) when (ex is not SaveCheckException { IsUnreadable: true })
        {
            // Half a backup or half a key under the name the user chose is worse than no file: later, nothing
            // tells it from a good one. The stream is closed by now, which deleting needs on Windows.
            await DeletePartialFileAsync();
            throw;
        }
    }

    /// <summary>Reads the file back, and throws unless it holds exactly what was written.</summary>
    /// <param name="content">What was written.</param>
    /// <param name="cancellationToken">A token to cancel the check.</param>
    /// <returns>A task that ends when the file was found to be whole.</returns>
    private async Task CheckAsync(byte[] content, CancellationToken cancellationToken)
    {
        bool isWhole;
        try
        {
            await using Stream stream = await _file.OpenReadAsync();
            isWhole = await HoldsExactlyAsync(stream, content, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Every type, on purpose: what a document provider throws is open-ended.
            throw new SaveCheckException(ex);
        }

        if (!isWhole)
        {
            throw new SaveCheckException();
        }
    }

    private static async Task<bool> HoldsExactlyAsync(Stream stream, byte[] content, CancellationToken cancellationToken)
    {
        byte[] buffer = new byte[CheckBufferSize];
        int offset = 0;
        int read;
        while ((read = await stream.ReadAsync(buffer, cancellationToken)) > 0)
        {
            if (read > content.Length - offset || !buffer.AsSpan(0, read).SequenceEqual(content.AsSpan(offset, read)))
            {
                return false;
            }

            offset += read;
        }

        return offset == content.Length;
    }

    /// <summary>
    /// Deletes what a failed write left behind. Never throws: the failure worth reporting is the write's.
    /// </summary>
    private async Task DeletePartialFileAsync()
    {
        try
        {
            await _file.DeleteAsync();
        }
        catch (Exception ex)
        {
            // A drive that was unplugged, a provider that went away. The type only: a message may name the file.
            _logger.LogWarning("A partly written file could not be deleted: {ExceptionType}.", ex.GetType().Name);
        }
    }
}
