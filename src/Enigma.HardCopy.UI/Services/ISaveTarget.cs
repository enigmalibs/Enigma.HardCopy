using System.Threading;
using System.Threading.Tasks;

namespace Enigma.HardCopy.UI.Services;

/// <summary>
/// A destination the user chose to write to — the backup PDF, or a recovered file.
/// </summary>
/// <remarks>
/// Abstract so that a ViewModel decides <i>what</i> to write, and is tested on that, without a platform storage
/// provider in the way. On a desktop the destination is a file; on a phone it is whatever document the user's
/// provider offers — on the device, on Google Drive, anywhere.
/// </remarks>
public interface ISaveTarget
{
    /// <summary>Gets the destination's name — a leaf name, with no directory part.</summary>
    string Name { get; }

    /// <summary>
    /// Gets the destination's full path when it has one, and its <see cref="Name"/> when it does not. Shown
    /// to the user, never parsed.
    /// </summary>
    string Location { get; }

    /// <summary>Writes <paramref name="content"/>, replacing whatever was there.</summary>
    /// <param name="content">The bytes to write.</param>
    /// <param name="cancellationToken">A token to cancel the write.</param>
    /// <returns>A task that completes when the bytes have been written and read back.</returns>
    /// <remarks>
    /// All or nothing, as far as the platform allows: when the write fails or is cancelled part-way, what it left is
    /// deleted before the exception reaches the caller. What was at the destination before is gone by then. The one file
    /// that is kept is one that cannot be read back: it may be whole.
    /// </remarks>
    /// <exception cref="System.ArgumentNullException"><paramref name="content"/> is <see langword="null"/>.</exception>
    /// <exception cref="SaveCheckException">
    /// The bytes were written, and the destination does not hold them or cannot be read.
    /// </exception>
    /// <exception cref="System.IO.IOException">The destination could not be written.</exception>
    /// <exception cref="System.UnauthorizedAccessException">The destination refused the write.</exception>
    /// <exception cref="System.OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    Task WriteAllBytesAsync(byte[] content, CancellationToken cancellationToken = default);
}
