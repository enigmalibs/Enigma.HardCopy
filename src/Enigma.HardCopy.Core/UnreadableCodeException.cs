using System;

namespace Enigma.HardCopy.Core;

/// <summary>
/// The exception thrown when a rendered QR symbol does not read back as the code it was made from, so that printing it would
/// produce a backup nobody can recover.
/// </summary>
/// <remarks>
/// A type of its own because a user can act on it: every backup gets a new ID, and with it other symbols, so composing it
/// again, or at another density, may well succeed.
/// </remarks>
public sealed class UnreadableCodeException : Exception
{
    /// <summary>Initializes a new instance of the <see cref="UnreadableCodeException"/> class.</summary>
    /// <param name="codeIndex">The code's position in <see cref="EncodedBackup.Codes"/>.</param>
    public UnreadableCodeException(int codeIndex)
        : base($"The QR symbol of code {codeIndex} does not read back as that code.")
    {
        CodeIndex = codeIndex;
    }

    /// <summary>
    /// Gets the code's position in <see cref="EncodedBackup.Codes"/>, which is the index it carries:
    /// <see cref="HardCopyFormat.MetadataIndex"/> is the metadata code.
    /// </summary>
    public int CodeIndex { get; }
}
