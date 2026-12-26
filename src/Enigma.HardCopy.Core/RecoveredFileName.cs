using System;
using System.Text;

namespace Enigma.HardCopy.Core;

/// <summary>
/// Turns the name a backup claims into one that is safe to show and to suggest.
/// </summary>
/// <remarks>
/// The name comes from paper, and anybody can print a backup. It must not lead out of the folder the user chose, and it must
/// read as what it is: a right-to-left override makes <c>report[RLO]fdp.exe</c> look like a PDF.
/// </remarks>
internal static class RecoveredFileName
{
    /// <summary>The longest name the common file systems take, in characters.</summary>
    private const int MaxLength = 255;

    /// <summary>What follows the last dot is an extension up to this length, its dot included.</summary>
    private const int MaxExtensionLength = 32;

    /// <summary>Makes a plain file name out of a recorded one.</summary>
    /// <param name="recorded">The name as the backup has it.</param>
    /// <returns>The name, unchanged when there is nothing wrong with it; empty when nothing usable is left.</returns>
    internal static string Normalize(string recorded)
    {
        // Both separators, on every system: a backup made on one is read on another.
        ReadOnlySpan<char> leaf = recorded.AsSpan(recorded.AsSpan().LastIndexOfAny('/', '\\') + 1);

        StringBuilder kept = new(leaf.Length);
        foreach (char character in leaf)
        {
            if (!char.IsControl(character) && !IsLineBreak(character) && !IsDirectionMark(character))
            {
                kept.Append(character);
            }
        }

        // Spaces at the end only: Windows drops those, and they hide what follows them. A name may begin with some.
        string name = kept.ToString().TrimEnd();

        return name is "." or ".." ? string.Empty : Shorten(name);
    }

    /// <summary>Cuts a name that is too long in the middle, so that its extension stays.</summary>
    private static string Shorten(string name)
    {
        if (name.Length <= MaxLength)
        {
            return name;
        }

        int dot = name.LastIndexOf('.');
        string extension = name.Length - dot <= MaxExtensionLength ? name[dot..] : string.Empty;
        int length = MaxLength - extension.Length;
        if (char.IsHighSurrogate(name[length - 1]))
        {
            length--;
        }

        return string.Concat(name.AsSpan(0, length), extension);
    }

    /// <summary>The line and the paragraph separator, which are no control characters to .NET.</summary>
    private static bool IsLineBreak(char character) => character is '\u2028' or '\u2029';

    /// <summary>
    /// The characters that only change the direction of the text around them. The joiners next to them stay: emoji and
    /// Persian names need those.
    /// </summary>
    private static bool IsDirectionMark(char character)
        => character is '\u061C' or '\u200E' or '\u200F'
            or (>= '\u202A' and <= '\u202E')
            or (>= '\u2066' and <= '\u2069');
}
