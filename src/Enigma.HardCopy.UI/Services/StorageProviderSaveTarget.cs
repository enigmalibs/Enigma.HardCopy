using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Avalonia.Platform.Storage;

namespace Enigma.HardCopy.UI.Services;

/// <summary>
/// An <see cref="ISaveTarget"/> over one of Avalonia's storage files.
/// </summary>
public sealed class StorageProviderSaveTarget : ISaveTarget
{
    private readonly IStorageFile _file;

    /// <summary>Initializes a new instance of the <see cref="StorageProviderSaveTarget"/> class.</summary>
    /// <param name="file">The file the user chose — on Android, a document provider's URI.</param>
    /// <exception cref="ArgumentNullException"><paramref name="file"/> is <see langword="null"/>.</exception>
    public StorageProviderSaveTarget(IStorageFile file)
    {
        ArgumentNullException.ThrowIfNull(file);

        _file = file;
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
                if (stream.CanSeek)
                {
                    stream.SetLength(0);
                }

                await stream.WriteAsync(content, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }
        }
        catch
        {
            // Half a backup or half a key under the name the user chose is worse than no file: later, nothing
            // tells it from a good one. The stream is closed by now, which deleting needs on Windows.
            await DeletePartialFileAsync();
            throw;
        }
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
            Trace.TraceWarning($"A partly written file could not be deleted: {ex.GetType().Name}.");
        }
    }
}
