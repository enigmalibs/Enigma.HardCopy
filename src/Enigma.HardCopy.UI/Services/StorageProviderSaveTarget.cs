using System;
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

        await using Stream stream = await _file.OpenWriteAsync();

        // Overwriting an existing file has to shorten it too. Whether a write stream opens truncated is not
        // documented, and is up to the provider on a phone. A backup or a recovered key file left with a previous,
        // longer file's tail glued to its end would be corrupt while still looking like a success.
        if (stream.CanSeek)
        {
            stream.SetLength(0);
        }

        await stream.WriteAsync(content, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }
}
