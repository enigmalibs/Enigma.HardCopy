using System;

namespace Enigma.HardCopy.Core;

/// <summary>
/// The exception thrown when a file or an image is larger than <see cref="InputLimits"/> allows — before it is read
/// whole, not after.
/// </summary>
/// <remarks>
/// A type of its own because it is neither an unreadable file nor a damaged one: the remedy is another file, and a caller
/// says so in its own words.
/// </remarks>
public sealed class InputTooLargeException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="InputTooLargeException"/> class.</summary>
    /// <param name="message">What was too large, and what the limit is.</param>
    public InputTooLargeException(string message)
        : base(message)
    {
    }
}
