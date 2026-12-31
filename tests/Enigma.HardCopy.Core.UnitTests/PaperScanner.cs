using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using PDFtoImage;
using SkiaSharp;
using Xunit;

namespace Enigma.HardCopy.Core.UnitTests;

/// <summary>
/// Prints a composed PDF and scans the sheets: what a recovery is given, made from the very bytes a user prints rather than
/// from symbols a test has laid out itself.
/// </summary>
internal static class PaperScanner
{
    /// <summary>PDFium must not be called from two threads at once, and test classes run side by side.</summary>
    private static readonly Lock _renderer = new();

    // The renderer names the platforms it runs on, and every one of these tests' is among them: they run on desktops.
#pragma warning disable CA1416

    /// <summary>Counts the sheets.</summary>
    internal static int CountPages(byte[] pdf)
    {
        lock (_renderer)
        {
            return Conversion.GetPageCount(pdf);
        }
    }

    private static SKBitmap Print(byte[] pdf, int page, int dpi)
    {
        lock (_renderer)
        {
            return Conversion.ToImage(pdf, page, options: new RenderOptions(Dpi: dpi));
        }
    }

#pragma warning restore CA1416

    /// <summary>Scans every sheet with a scanner nothing is wrong with.</summary>
    /// <param name="pdf">The document.</param>
    /// <param name="dpi">The scanner's resolution.</param>
    /// <returns>One PNG for each sheet.</returns>
    internal static IReadOnlyList<byte[]> Scan(byte[] pdf, int dpi)
        => [.. Enumerable.Range(0, CountPages(pdf)).Select(page => ScanSheet(pdf, page, dpi))];

    /// <summary>Scans one sheet with a scanner nothing is wrong with.</summary>
    /// <param name="pdf">The document.</param>
    /// <param name="page">Which sheet, from 0.</param>
    /// <param name="dpi">The scanner's resolution.</param>
    /// <returns>A PNG.</returns>
    internal static byte[] ScanSheet(byte[] pdf, int page, int dpi)
    {
        using SKBitmap sheet = Print(pdf, page, dpi);
        using SKData png = sheet.Encode(SKEncodedImageFormat.Png, 100);

        return png.ToArray();
    }

    /// <summary>
    /// Scans one sheet the way it happens at home: laid down a little crooked, slightly out of focus, with some noise, and
    /// stored as a JPEG. The same arguments give the same picture.
    /// </summary>
    /// <param name="pdf">The document.</param>
    /// <param name="page">Which sheet, from 0.</param>
    /// <param name="dpi">The scanner's resolution.</param>
    /// <param name="degrees">How crooked the sheet lies.</param>
    /// <param name="blur">The blur's standard deviation, in pixels.</param>
    /// <returns>A JPEG of ordinary quality.</returns>
    internal static byte[] ScanSheetBadly(byte[] pdf, int page, int dpi, float degrees, float blur)
    {
        const int jpegQuality = 75;

        using SKBitmap sheet = Print(pdf, page, dpi);
        SKImageInfo grey = new(sheet.Width, sheet.Height, SKColorType.Gray8, SKAlphaType.Opaque);
        using SKSurface glass = SKSurface.Create(grey);
        glass.Canvas.Clear(SKColors.White);
        glass.Canvas.RotateDegrees(degrees, sheet.Width / 2f, sheet.Height / 2f);
        using (SKImage image = SKImage.FromBitmap(sheet))
        {
            glass.Canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Linear));
        }

        byte[] pixels = new byte[grey.Width * grey.Height];
        GCHandle handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try
        {
            using SKImage lying = glass.Snapshot();
            Assert.True(lying.ReadPixels(grey, handle.AddrOfPinnedObject(), grey.Width, 0, 0));
            RecoveryFixtures.Blur(pixels, grey.Width, grey.Height, blur);
            AddNoise(pixels);

            using SKImage scan = SKImage.FromPixelCopy(grey, handle.AddrOfPinnedObject(), grey.Width);
            using SKData jpeg = scan.Encode(SKEncodedImageFormat.Jpeg, jpegQuality);

            return jpeg.ToArray();
        }
        finally
        {
            handle.Free();
        }
    }

    private static void AddNoise(byte[] pixels)
    {
        const double strength = 8;

        Random random = new(pixels.Length);
        for (int index = 0; index < pixels.Length; index++)
        {
            // Neither black nor white is pure on paper.
            double shade = 20 + (pixels[index] * 220 / 255.0);
            double grain = (random.NextDouble() + random.NextDouble() - 1) * strength;
            pixels[index] = (byte)Math.Clamp(shade + grain, byte.MinValue, byte.MaxValue);
        }
    }
}
