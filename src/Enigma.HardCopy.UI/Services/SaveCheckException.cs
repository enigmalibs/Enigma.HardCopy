using System;
using System.IO;

namespace Enigma.HardCopy.UI.Services;

/// <summary>
/// The exception thrown when a file was written without an error, and reading it back did not show that it holds what
/// was written.
/// </summary>
/// <remarks>
/// A type of its own because the user has to be told something else than for a write that failed: there may be a file at
/// the destination, and it is not to be relied on.
/// </remarks>
public sealed class SaveCheckException : IOException
{
    /// <summary>Initializes a new instance of the <see cref="SaveCheckException"/> class for a file that holds something else.</summary>
    public SaveCheckException()
        : base("The file does not hold what was written to it.")
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SaveCheckException"/> class for a file that cannot be read back.</summary>
    /// <param name="innerException">Why it cannot be read.</param>
    public SaveCheckException(Exception innerException)
        : base("The file was written, but could not be read back.", innerException)
    {
        IsUnreadable = true;
    }

    /// <summary>
    /// Gets a value indicating whether the file could not be read back at all. It may be whole then, and is kept;
    /// otherwise it is known to be wrong.
    /// </summary>
    public bool IsUnreadable { get; }
}
