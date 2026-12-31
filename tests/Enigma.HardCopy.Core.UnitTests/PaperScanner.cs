using System.Collections.Generic;
using PDFtoImage;
using SkiaSharp;

namespace Enigma.HardCopy.Core.UnitTests;

/// <summary>
/// Prints a composed PDF and scans the sheets: what a recovery is given, made from the very bytes a user prints rather than
/// from symbols a test has laid out itself.
/// </summary>
internal static class PaperScanner
{
    // The renderer names the platforms it runs on, and every one of these tests' is among them: they run on desktops.
#pragma warning disable CA1416

    /// <summary>Counts the sheets.</summary>
    internal static int CountPages(byte[] pdf) => Conversion.GetPageCount(pdf);

    private static SKBitmap Print(byte[] pdf, int page, int dpi)
        => Conversion.ToImage(pdf, page, options: new RenderOptions(Dpi: dpi));

#pragma warning restore CA1416

    /// <summary>Scans every sheet with a scanner nothing is wrong with.</summary>
    /// <param name="pdf">The document.</param>
    /// <param name="dpi">The scanner's resolution.</param>
    /// <returns>One PNG for each sheet.</returns>
    internal static IReadOnlyList<byte[]> Scan(byte[] pdf, int dpi)
    {
        List<byte[]> scans = [];
        for (int page = 0; page < CountPages(pdf); page++)
        {
            using SKBitmap sheet = Print(pdf, page, dpi);
            using SKData png = sheet.Encode(SKEncodedImageFormat.Png, 100);
            scans.Add(png.ToArray());
        }

        return scans;
    }
}
