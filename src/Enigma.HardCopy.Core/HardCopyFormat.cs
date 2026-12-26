using System.Globalization;

namespace Enigma.HardCopy.Core;

/// <summary>
/// Constants describing the Enigma.HardCopy barcode payload format.
/// </summary>
/// <remarks>
/// Every generated QR code carries a single ASCII string of the shape
/// <c>EHC1:&lt;BID&gt;:&lt;IDX&gt;/&lt;TOT&gt;:&lt;CRC&gt;:&lt;PAYLOAD&gt;</c>, whose characters all
/// belong to <see cref="AlphanumericCharset"/> so the code stays in QR alphanumeric mode and remains
/// typable by hand during an app-less recovery.
/// </remarks>
public static class HardCopyFormat
{
    /// <summary>The format magic, identifying a code as an Enigma.HardCopy payload.</summary>
    public const string Magic = "EHC";

    /// <summary>
    /// The payload format version. Bump this on any breaking change to the code layout, so a decoder
    /// can reject payloads it does not understand instead of misreading them.
    /// </summary>
    public const int Version = 1;

    /// <summary>The field separator between the header fields of a code.</summary>
    public const char FieldSeparator = ':';

    /// <summary>The separator between the chunk index and the total chunk count.</summary>
    public const char IndexSeparator = '/';

    /// <summary>The barcode index reserved for the metadata block; data chunks start at 1.</summary>
    public const int MetadataIndex = 0;

    /// <summary>
    /// The length of a backup ID, in <see cref="Base32"/> characters. Four characters carry 20 bits of
    /// entropy — enough to make accidentally mixing scans from two different backups detectable, which
    /// is all the ID is for.
    /// </summary>
    public const int BackupIdLength = 4;

    /// <summary>
    /// The length of the CRC-32 field of a code header, in hexadecimal characters (a CRC-32 is 32 bits,
    /// so always exactly 8, zero-padded).
    /// </summary>
    public const int CrcHexLength = 8;

    /// <summary>
    /// The most data chunks one backup may be made of, and so the largest total a code may claim.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The CRC-32 of a code covers its payload and not its header, so a total is a claim nobody has checked: a
    /// damaged or crafted code can say two billion as easily as twelve. Everything that sizes or loops over
    /// something by the total relies on this bound.
    /// </para>
    /// <para>
    /// Five digits is thousands of printed pages at any density — far beyond what anyone prints, scans or types
    /// back in — while a list of that many indexes is still only a few hundred kilobytes.
    /// </para>
    /// </remarks>
    public const int MaxChunkCount = 99_999;

    /// <summary>
    /// The 45-character QR alphanumeric-mode charset. Every character of a generated code is drawn
    /// from this set, which is what keeps the encoding overhead near 10% instead of forcing byte mode.
    /// </summary>
    public const string AlphanumericCharset = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ $%*+-./:";

    /// <summary>
    /// The leading token of every code — <see cref="Magic"/> followed by <see cref="Version"/>
    /// (for example <c>EHC1</c>).
    /// </summary>
    public static string Prefix => Magic + Version.ToString(CultureInfo.InvariantCulture);
}
