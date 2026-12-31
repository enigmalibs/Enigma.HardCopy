using System;

namespace Enigma.HardCopy.Core;

/// <summary>
/// The exception thrown when a backup would be printed on more pages than <see cref="InputLimits.MaxPageCount"/>.
/// </summary>
/// <remarks>
/// A type of its own because a user can act on it: a larger chunk size or a smaller file cures it, and a caller needs the
/// count to say so.
/// </remarks>
public sealed class TooManyPagesException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="TooManyPagesException"/> class.</summary>
    /// <param name="pageCount">The number of pages the backup would need.</param>
    public TooManyPagesException(int pageCount)
        : base($"The backup needs {pageCount} pages; at most {InputLimits.MaxPageCount} are composed.")
    {
        PageCount = pageCount;
    }

    /// <summary>Gets the number of pages the backup would need.</summary>
    public int PageCount { get; }
}
