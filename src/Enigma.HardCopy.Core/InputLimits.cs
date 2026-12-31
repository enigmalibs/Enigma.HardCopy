namespace Enigma.HardCopy.Core;

/// <summary>
/// How much of what comes from outside — a file, an image, a size a code claims — is read before it is refused, and how much
/// is printed.
/// </summary>
/// <remarks>
/// Everything here works in memory, so without a bound a disc image picked by mistake, or a tiny file whose header claims
/// an enormous picture, ends the process with an <see cref="System.OutOfMemoryException"/> nobody can catch usefully. The
/// limits are far above what a paper backup is for, and low enough to be read on an ordinary computer.
/// </remarks>
public static class InputLimits
{
    /// <summary>
    /// The largest file a backup is made of, and so the largest one a recovery rebuilds: 256 MiB.
    /// </summary>
    /// <remarks>
    /// One limit for both directions: what a backup accepts, a recovery has to accept as well. An incompressible file
    /// meets <see cref="MaxPageCount"/> long before this; only one that compresses well gets here.
    /// </remarks>
    public const int MaxFileSizeInBytes = 256 * 1024 * 1024;

    /// <summary>The most pages a backup is composed on: 500, a ream of paper.</summary>
    /// <remarks>
    /// About 6 MB at the default density. The whole document is made in memory: at this limit that takes a minute and about
    /// 2 GB. A recovery knows no such limit.
    /// </remarks>
    public const int MaxPageCount = 500;

    /// <summary>The largest image file that is read: 256 MiB, more than an uncompressed A4 scan at 600 dpi.</summary>
    public const int MaxImageFileSizeInBytes = 256 * 1024 * 1024;

    /// <summary>
    /// The most pixels an image may have: 150 million. An A4 page scanned at 1,200 dpi has 139 million.
    /// </summary>
    /// <remarks>
    /// A limit of its own because the size of an image file says nothing about the size of its picture: a few hundred
    /// bytes can describe one of many gigabytes.
    /// </remarks>
    public const int MaxImagePixelCount = 150_000_000;

    /// <summary>Answers whether a picture has more pixels than <see cref="MaxImagePixelCount"/>.</summary>
    /// <param name="width">The picture's width in pixels.</param>
    /// <param name="height">The picture's height in pixels.</param>
    /// <returns><see langword="true"/> when the picture is too large to decode.</returns>
    public static bool IsImageTooLarge(int width, int height) => (long)width * height > MaxImagePixelCount;
}
