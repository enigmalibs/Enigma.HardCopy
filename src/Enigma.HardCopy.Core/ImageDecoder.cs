using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using SkiaSharp;
using ZXing;
using ZXing.Common;
using ZXing.SkiaSharp;

namespace Enigma.HardCopy.Core;

/// <summary>
/// Reads the QR codes out of an imported image — a scan or a photograph of a printed backup page.
/// </summary>
/// <remarks>
/// <para>
/// This type is the seam between a recovery and the barcode-reading library, as
/// <see cref="QrRenderer"/> is on the way out. Nothing of ZXing.Net or SkiaSharp crosses it: an image goes
/// in as a stream and code strings come out, so either library can be replaced without touching
/// <see cref="RecoverySession"/>. The image formats are whatever SkiaSharp decodes, which covers the PNG,
/// JPEG and BMP a scanner or a phone produces.
/// </para>
/// <para>
/// <b>One page, many codes.</b> A sheet carries a dozen symbols, so the reader is asked for all of them in
/// one pass — a single-barcode read would return one arbitrary symbol per page and quietly lose the rest.
/// </para>
/// <para>
/// A single symbol that fills the image is a different problem: a photograph of it has far larger modules than a
/// scanned page, and an exported one has nothing around it. Both reach a recovery in practice, the first when a
/// user retries the one code a scan did not give, so an image is read at several sizes, and once more as a pure
/// symbol, before it is reported as holding no codes.
/// </para>
/// <para>
/// <b>Two kinds of input.</b> An imported image arrives encoded — PNG, JPEG, BMP — through
/// <see cref="TryReadCodes"/>. A live camera frame arrives as raw luminance through
/// <see cref="ReadCodes(byte[], int, int, int)"/>:
/// a camera's Y plane is already exactly what the reader binarizes, so it is read as it comes, with no
/// colour conversion and no image codec in the way.
/// </para>
/// <para>
/// Decoding is synchronous and CPU-bound: like <see cref="QrRenderer"/> and <see cref="PdfComposer"/>, it
/// does not choose a thread for the caller. A UI caller imports images from a background task.
/// </para>
/// </remarks>
public static class ImageDecoder
{
    /// <summary>How often an imported image is halved and read again.</summary>
    private const int MaxHalvings = 2;

    /// <summary>
    /// The side of the smallest image that is halved. Below it, not even a symbol that fills the image has modules to spare.
    /// </summary>
    private const int MinSideToHalve = 400;

    /// <summary>
    /// Attempts to read every QR code in <paramref name="image"/>. Returns <see langword="false"/> only when
    /// the bytes are not a decodable image — a readable image with no codes on it succeeds with an empty
    /// list, which is a different thing to tell the user.
    /// </summary>
    /// <param name="image">The image's bytes, read from the stream's current position to its end.</param>
    /// <param name="codes">
    /// When this method returns <see langword="true"/>, the text of every code found, in the order the
    /// reader found them; otherwise <see langword="null"/>.
    /// </param>
    /// <returns><see langword="true"/> if <paramref name="image"/> was decodable as an image.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="image"/> is <see langword="null"/>.</exception>
    /// <exception cref="InputTooLargeException">
    /// The picture has more than <see cref="InputLimits.MaxImagePixelCount"/> pixels.
    /// </exception>
    public static bool TryReadCodes(Stream image, [NotNullWhen(true)] out IReadOnlyList<string>? codes)
    {
        ArgumentNullException.ThrowIfNull(image);

        // The codec reads the header only. The picture's size is checked there, because decoding starts by allocating it.
        using SKCodec? codec = SKCodec.Create(image);
        if (codec is not null && InputLimits.IsImageTooLarge(codec.Info.Width, codec.Info.Height))
        {
            throw new InputTooLargeException(
                $"The image is {codec.Info.Width}×{codec.Info.Height}; at most {InputLimits.MaxImagePixelCount} pixels "
                + "are decoded.");
        }

        using SKBitmap? bitmap = codec is null ? null : SKBitmap.Decode(codec);
        if (bitmap is null)
        {
            codes = null;
            return false;
        }

        codes = ReadCodes(bitmap);
        return true;
    }

    /// <summary>
    /// Reads every QR code in one frame of a live camera feed, given as 8-bit luminance — the Y plane of a
    /// YUV frame, used as the camera delivers it.
    /// </summary>
    /// <param name="luminance">
    /// The frame's pixels, one byte each, row after row, each row starting <paramref name="rowStride"/> bytes
    /// after the one before. The last row may stop at its last pixel rather than at the stride — a camera
    /// plane's buffer commonly does — so <c>rowStride × (height − 1) + width</c> bytes are enough.
    /// </param>
    /// <param name="width">The frame's width in pixels.</param>
    /// <param name="height">The frame's height in pixels.</param>
    /// <param name="rowStride">
    /// The distance in bytes from the start of one row to the start of the next; at least
    /// <paramref name="width"/>, larger when the camera pads its rows.
    /// </param>
    /// <returns>The text of every code found, in the order the reader found them; empty when there is none.</returns>
    /// <remarks>
    /// <para>
    /// The search is as thorough as for an imported image, even though a live frame is retried by the next
    /// one. Otherwise the multi-symbol detector samples only every few rows and misses symbols outright — a
    /// frame holding four codes reads as one — so a phone held over a page would collect its codes one at a
    /// time instead of all at once. A caller that cannot afford the cost drops frames while a read is running
    /// rather than reading each one less thoroughly.
    /// </para>
    /// <para>
    /// Unlike an image, a frame is read at its own size only. It has too few pixels for a symbol's modules to be
    /// too large, and halving it as well found nothing more in simulated frames.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="luminance"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="width"/> or <paramref name="height"/> is not positive, or <paramref name="rowStride"/> is
    /// less than <paramref name="width"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="luminance"/> is shorter than the frame its dimensions describe.
    /// </exception>
    public static IReadOnlyList<string> ReadCodes(byte[] luminance, int width, int height, int rowStride)
    {
        ArgumentNullException.ThrowIfNull(luminance);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfLessThan(rowStride, width);

        long requiredLength = ((long)rowStride * (height - 1)) + width;
        if (luminance.Length < requiredLength)
        {
            throw new ArgumentException(
                $"A {width}×{height} frame with a row stride of {rowStride} needs at least {requiredLength} bytes; "
                + $"the buffer holds {luminance.Length}.",
                nameof(luminance));
        }

        PlanarYUVLuminanceSource frame = new(
            luminance,
            dataWidth: rowStride,
            dataHeight: height,
            left: 0,
            top: 0,
            width,
            height,
            reverseHoriz: false);

        return SymbolReader.ReadAll(frame);
    }

    /// <summary>Reads a picture at its own size, and at a half and a quarter of it.</summary>
    /// <remarks>
    /// The reader tells black from white by what lies some forty pixels around. A scan has several modules in there. A phone's
    /// photograph of one code, with fifteen pixels or more to a module, has two, and reads better when it is smaller. All sizes
    /// are always read, because one of them may find some of the codes in view and hide that it has missed the others.
    /// </remarks>
    private static IReadOnlyList<string> ReadCodes(SKBitmap bitmap)
    {
        LuminanceSource picture = new SKBitmapLuminanceSource(bitmap);
        List<string> codes = [.. SymbolReader.ReadAll(picture)];
        for (int halvings = 0; halvings < MaxHalvings && Math.Min(picture.Width, picture.Height) >= MinSideToHalve; halvings++)
        {
            picture = Halve(picture);
            foreach (string code in SymbolReader.ReadAll(picture))
            {
                if (!codes.Contains(code))
                {
                    codes.Add(code);
                }
            }
        }

        if (codes.Count > 0)
        {
            return codes;
        }

        // Nothing on the page — or a single symbol cropped so tightly that no corner mark stands clear of the picture's edge.
        Result? single = CreatePureReader().Decode(bitmap);

        return single is null ? [] : [single.Text];
    }

    /// <summary>Makes a picture half as wide and half as high, each pixel the average of four.</summary>
    private static PlanarYUVLuminanceSource Halve(LuminanceSource picture)
    {
        int width = picture.Width / 2;
        int height = picture.Height / 2;
        byte[] pixels = picture.Matrix;
        byte[] halved = new byte[width * height];
        for (int y = 0; y < height; y++)
        {
            int above = 2 * y * picture.Width;
            int below = above + picture.Width;
            for (int x = 0; x < width; x++)
            {
                int left = 2 * x;
                int sum = pixels[above + left] + pixels[above + left + 1] + pixels[below + left] + pixels[below + left + 1];
                halved[(y * width) + x] = (byte)((sum + 2) / 4);
            }
        }

        return new PlanarYUVLuminanceSource(halved, width, height, left: 0, top: 0, width, height, reverseHoriz: false);
    }

    /// <summary>
    /// Builds the reader for an image that is one QR symbol and nothing else, upright and undistorted: a rendered or an
    /// exported one.
    /// </summary>
    private static ZXing.SkiaSharp.BarcodeReader CreatePureReader() => new()
    {
        Options = new DecodingOptions
        {
            PossibleFormats = [BarcodeFormat.QR_CODE],
            PureBarcode = true,
            TryHarder = true,
        },
    };
}
