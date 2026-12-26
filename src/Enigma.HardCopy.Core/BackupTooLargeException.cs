using System;

namespace Enigma.HardCopy.Core;

/// <summary>
/// The exception thrown when a file needs more codes than one backup may hold —
/// <see cref="HardCopyFormat.MaxChunkCount"/>.
/// </summary>
/// <remarks>
/// A type of its own because it is the one encoding failure a user can act on: a larger chunk size or a smaller
/// file cures it, and a caller needs both counts to say so.
/// </remarks>
public sealed class BackupTooLargeException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="BackupTooLargeException"/> class.</summary>
    /// <param name="chunkCount">The number of data chunks the file would need.</param>
    public BackupTooLargeException(int chunkCount)
        : base($"The file needs {chunkCount} data chunks; a backup holds at most {HardCopyFormat.MaxChunkCount}.")
    {
        ChunkCount = chunkCount;
    }

    /// <summary>Gets the number of data chunks the file would need.</summary>
    public int ChunkCount { get; }

    /// <summary>Throws when <paramref name="chunkCount"/> is more than one backup may hold.</summary>
    /// <param name="chunkCount">The number of data chunks a file would need.</param>
    /// <exception cref="BackupTooLargeException"><paramref name="chunkCount"/> is too large.</exception>
    internal static void ThrowIfTooMany(int chunkCount)
    {
        if (chunkCount > HardCopyFormat.MaxChunkCount)
        {
            throw new BackupTooLargeException(chunkCount);
        }
    }
}
