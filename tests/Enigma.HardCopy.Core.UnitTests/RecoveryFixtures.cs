using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using Enigma.HardCopy.Core.UnitTests.TestDoubles;
using Enigma.HardCopy.TestSupport;
using SkiaSharp;
using Xunit;

namespace Enigma.HardCopy.Core.UnitTests;

/// <summary>
/// The fixtures the recovery suites share: real backups from the encoder, fabricated backups whose metadata
/// block says something untrue, damaged codes, and images of printed pages.
/// </summary>
/// <remarks>
/// The fabricated backups are the interesting half. A recovery has to cope with codes it did not produce —
/// a metadata block recording the wrong hash, or claiming a gzip stream that is not one — and those cannot
/// be obtained from <see cref="BackupEncoder"/>, which by construction only ever tells the truth. Building
/// them here, from the same primitives the encoder uses, is what lets those paths be tested at all.
/// </remarks>
internal static class RecoveryFixtures
{
    internal const string FileName = "keys.kdbx";

    /// <summary>A backup ID that is not <see cref="FixedBackupIdGenerator.DefaultBackupId"/>.</summary>
    internal const string ForeignBackupId = "M4XZ";

    /// <summary>Encodes <paramref name="content"/> the way the application does.</summary>
    internal static async Task<EncodedBackup> EncodeAsync(
        byte[] content,
        string fileName = FileName,
        EncodeOptions? options = null,
        string backupId = FixedBackupIdGenerator.DefaultBackupId)
    {
        using MemoryStream stream = new(content);

        return await new BackupEncoder(new FixedBackupIdGenerator(backupId), new FixedTimeProvider())
            .EncodeAsync(stream, fileName, options, TestContext.Current.CancellationToken);
    }

    /// <summary>Formats one code the way <see cref="BackupEncoder"/> does, from bytes chosen by the caller.</summary>
    internal static string Code(string backupId, int index, int total, ReadOnlySpan<byte> bytes)
        => HeaderCodec.FormatCode(new CodeHeader(backupId, index, total, Crc32.Compute(bytes)), Base32.Encode(bytes));

    /// <summary>
    /// Builds a complete, internally consistent set of codes — every CRC correct — around a metadata block
    /// the caller composed. What the metadata block <i>says</i> is entirely up to the caller: that is the
    /// point of this helper.
    /// </summary>
    internal static IReadOnlyList<string> Fabricate(
        BackupMetadata metadata,
        byte[] payload,
        string backupId = FixedBackupIdGenerator.DefaultBackupId)
    {
        IReadOnlyList<ReadOnlyMemory<byte>> chunks = Chunker.Split(payload, metadata.ChunkSizeInBytes);
        List<string> codes =
        [
            Code(
                backupId,
                HardCopyFormat.MetadataIndex,
                chunks.Count,
                Encoding.UTF8.GetBytes(BackupMetadataCodec.Format(metadata))),
        ];

        for (int index = 0; index < chunks.Count; index++)
        {
            codes.Add(Code(backupId, index + 1, chunks.Count, chunks[index].Span));
        }

        return codes;
    }

    /// <summary>
    /// A metadata block describing <paramref name="original"/>. Every field a test wants to lie about is a
    /// parameter; the defaults tell the truth.
    /// </summary>
    internal static BackupMetadata Metadata(
        byte[] original,
        bool isCompressed = false,
        bool isEncrypted = false,
        string? sha256Hex = null,
        string fileName = FileName,
        int chunkSizeInBytes = (int)ChunkSizePreset.Medium,
        long? originalSizeInBytes = null)
        => new()
        {
            FileName = fileName,
            OriginalSizeInBytes = originalSizeInBytes ?? original.Length,
            Sha256Hex = sha256Hex ?? Sha256Hex(original),
            IsCompressed = isCompressed,
            IsEncrypted = isEncrypted,
            ChunkSizeInBytes = chunkSizeInBytes,
            CreatedOn = FixedTimeProvider.DefaultDate,
        };

    internal static string Sha256Hex(byte[] content) => Convert.ToHexStringLower(SHA256.HashData(content));

    internal static byte[] Gzip(byte[] content)
    {
        using MemoryStream buffer = new();
        using (GZipStream gzip = new(buffer, CompressionLevel.SmallestSize, leaveOpen: true))
        {
            gzip.Write(content);
        }

        return buffer.ToArray();
    }

    /// <summary>
    /// Alters one character in the middle of a code's payload, as a misread scan or a typo would. The
    /// position matters: mid-payload the Base32 still decodes, so the damage is caught by the CRC-32 rather
    /// than by the codec's symbol-count and padding rules.
    /// </summary>
    internal static string FlipPayloadCharacter(string code) => FlipCharacter(code, PayloadMiddle(code));

    /// <summary>Alters the very last character of a code, where the codec's padding rules also apply.</summary>
    internal static string FlipLastPayloadCharacter(string code) => FlipCharacter(code, code.Length - 1);

    /// <summary>Cuts a code short, keeping <paramref name="length"/> characters.</summary>
    internal static string Truncate(string code, int length) => code[..length];

    /// <summary>Cuts a code's payload in half, leaving the header and the field count intact.</summary>
    internal static string TruncatePayload(string code) => code[..PayloadMiddle(code)];

    /// <summary>Renders one code as the PNG a symbol on paper would scan to.</summary>
    internal static byte[] RenderSymbol(string code, int pixelsPerModule = 4)
        => QrRenderer.Render(code, new QrRenderOptions { PixelsPerModule = pixelsPerModule }).Png;

    /// <summary>
    /// Draws several symbols on one white sheet, as a printed page holds them — the shape an imported scan
    /// really has, and the one that makes the reader find many codes in a single image.
    /// </summary>
    internal static byte[] RenderPage(
        IReadOnlyList<string> codes,
        int columns = 3,
        int pixelsPerModule = 4,
        SKEncodedImageFormat format = SKEncodedImageFormat.Png)
    {
        const int margin = 24;
        const int gap = 16;

        List<SKImage> symbols = [];
        try
        {
            foreach (string code in codes)
            {
                symbols.Add(SKImage.FromEncodedData(RenderSymbol(code, pixelsPerModule)));
            }

            int cell = symbols.Max(symbol => symbol.Width);
            int rows = ((symbols.Count - 1) / columns) + 1;
            int width = (2 * margin) + (columns * cell) + ((columns - 1) * gap);
            int height = (2 * margin) + (rows * cell) + ((rows - 1) * gap);

            using SKSurface surface = SKSurface.Create(new SKImageInfo(width, height));
            surface.Canvas.Clear(SKColors.White);
            for (int index = 0; index < symbols.Count; index++)
            {
                surface.Canvas.DrawImage(
                    symbols[index],
                    margin + ((index % columns) * (cell + gap)),
                    margin + ((index / columns) * (cell + gap)),
                    SKSamplingOptions.Default);
            }

            return Encode(surface, format);
        }
        finally
        {
            foreach (SKImage symbol in symbols)
            {
                symbol.Dispose();
            }
        }
    }

    /// <summary>A readable image with nothing on it — an accidentally blank scan.</summary>
    internal static byte[] BlankImage(int size = 400)
    {
        using SKSurface surface = SKSurface.Create(new SKImageInfo(size, size));
        surface.Canvas.Clear(SKColors.White);

        return Encode(surface, SKEncodedImageFormat.Png);
    }

    /// <summary>
    /// Re-encodes a PNG as an uncompressed 24-bit BMP. Skia decodes BMP but does not write it, and the
    /// application claims to accept BMP imports, so the format needs a file to prove it against.
    /// </summary>
    internal static byte[] ToBmp(byte[] png)
    {
        const int fileHeaderSize = 14;
        const int infoHeaderSize = 40;

        using SKBitmap? bitmap = SKBitmap.Decode(png);
        Assert.NotNull(bitmap);

        int stride = ((bitmap.Width * 3) + 3) / 4 * 4;
        int pixelDataSize = stride * bitmap.Height;
        byte[] bmp = new byte[fileHeaderSize + infoHeaderSize + pixelDataSize];

        using (MemoryStream stream = new(bmp))
        using (BinaryWriter writer = new(stream, Encoding.ASCII))
        {
            writer.Write((byte)'B');
            writer.Write((byte)'M');
            writer.Write(bmp.Length);
            writer.Write(0);
            writer.Write(fileHeaderSize + infoHeaderSize);

            writer.Write(infoHeaderSize);
            writer.Write(bitmap.Width);
            writer.Write(bitmap.Height);
            writer.Write((short)1);
            writer.Write((short)24);
            writer.Write(0);
            writer.Write(pixelDataSize);
            writer.Write(0);
            writer.Write(0);
            writer.Write(0);
            writer.Write(0);

            // BMP rows run bottom to top, and each pixel is written blue, green, red.
            for (int y = bitmap.Height - 1; y >= 0; y--)
            {
                long rowStart = stream.Position;
                for (int x = 0; x < bitmap.Width; x++)
                {
                    SKColor pixel = bitmap.GetPixel(x, y);
                    writer.Write(pixel.Blue);
                    writer.Write(pixel.Green);
                    writer.Write(pixel.Red);
                }

                stream.Position = rowStart + stride;
            }
        }

        return bmp;
    }

    /// <summary>
    /// Turns an encoded image into the Y plane a camera would deliver for it: one luminance byte per pixel,
    /// the image framed by a white border — the paper around a symbol — and every row padded to a stride wider
    /// than the frame, as camera buffers commonly are.
    /// </summary>
    /// <param name="image">The encoded image — a rendered symbol or page.</param>
    /// <param name="border">The white margin added on every side, in pixels.</param>
    /// <param name="rowPadding">The bytes of padding after each row.</param>
    /// <param name="trimLastRow">
    /// Whether the buffer ends at the last row's last pixel instead of at its padding, as the last row of a
    /// camera plane commonly does.
    /// </param>
    /// <returns>The frame.</returns>
    internal static LuminanceFrame ToLuminanceFrame(byte[] image, int border = 64, int rowPadding = 48, bool trimLastRow = false)
    {
        using SKBitmap? bitmap = SKBitmap.Decode(image);
        Assert.NotNull(bitmap);

        int width = bitmap.Width + (2 * border);
        int height = bitmap.Height + (2 * border);
        int stride = width + rowPadding;
        int length = trimLastRow ? (stride * (height - 1)) + width : stride * height;

        byte[] pixels = new byte[length];
        Array.Fill(pixels, (byte)0xFF);
        for (int y = 0; y < bitmap.Height; y++)
        {
            for (int x = 0; x < bitmap.Width; x++)
            {
                SKColor color = bitmap.GetPixel(x, y);
                pixels[((y + border) * stride) + x + border] =
                    (byte)(((color.Red * 299) + (color.Green * 587) + (color.Blue * 114)) / 1000);
            }
        }

        return new LuminanceFrame(pixels, width, height, stride);
    }

    /// <summary>
    /// A symbol or a page as a phone's camera delivers it: small, turned, tilted, slightly out of focus, lit from one side
    /// and noisy. Its middle is the middle of the frame, and what does not fit is cut off. The same arguments give the same
    /// frame.
    /// </summary>
    /// <param name="paper">The rendered symbol or page.</param>
    /// <param name="renderedPixelsPerModule">How large a module is in it.</param>
    /// <param name="pixelsPerModule">How large the camera sees a module.</param>
    /// <param name="degrees">How far the phone is turned.</param>
    /// <param name="tilt">How far it is tilted; 0.1 makes one side of the frame about a tenth larger than the middle.</param>
    /// <param name="blur">The blur's standard deviation, in pixels.</param>
    /// <param name="width">The frame's width.</param>
    /// <param name="height">The frame's height.</param>
    /// <returns>The frame.</returns>
    internal static LuminanceFrame Photograph(
        byte[] paper,
        int renderedPixelsPerModule,
        float pixelsPerModule,
        float degrees,
        float tilt,
        float blur,
        int width = 1920,
        int height = 1080)
    {
        const double noise = 12;

        using SKImage image = SKImage.FromEncodedData(paper);
        float scale = pixelsPerModule / renderedPixelsPerModule;
        SKMatrix perspective = SKMatrix.Identity;
        perspective.Persp0 = tilt / width;
        perspective.Persp1 = tilt / (2 * width);

        using SKSurface surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Gray8, SKAlphaType.Opaque));
        surface.Canvas.Clear(SKColors.White);
        surface.Canvas.SetMatrix(SKMatrix.CreateTranslation(-image.Width / 2f, -image.Height / 2f)
            .PostConcat(SKMatrix.CreateScale(scale, scale))
            .PostConcat(SKMatrix.CreateRotationDegrees(degrees))
            .PostConcat(perspective)
            .PostConcat(SKMatrix.CreateTranslation(width / 2f, height / 2f)));
        surface.Canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));

        byte[] pixels = new byte[width * height];
        GCHandle handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
        try
        {
            using SKImage photograph = surface.Snapshot();
            Assert.True(photograph.ReadPixels(photograph.Info, handle.AddrOfPinnedObject(), width, 0, 0));
        }
        finally
        {
            handle.Free();
        }

        // Not with Skia's blur: it rounds small ones, and draws 0.8 and 1.1 pixels alike.
        Blur(pixels, width, height, blur);

        Random random = new(width);
        for (int index = 0; index < pixels.Length; index++)
        {
            double ink = 25 + (pixels[index] * 200 / 255.0);
            double light = 0.75 + (0.25 * (index % width) / width);
            double grain = (random.NextDouble() + random.NextDouble() - 1) * noise;
            pixels[index] = (byte)Math.Clamp((ink * light) + grain, byte.MinValue, byte.MaxValue);
        }

        return new LuminanceFrame(pixels, width, height, width);
    }

    /// <summary>Stores a frame as a phone stores a photograph, for an import rather than for the live camera.</summary>
    internal static byte[] ToJpeg(LuminanceFrame frame)
    {
        SKImageInfo info = new(frame.Width, frame.Height, SKColorType.Gray8, SKAlphaType.Opaque);
        GCHandle handle = GCHandle.Alloc(frame.Pixels, GCHandleType.Pinned);
        try
        {
            using SKImage image = SKImage.FromPixelCopy(info, handle.AddrOfPinnedObject(), frame.RowStride);
            using SKData jpeg = image.Encode(SKEncodedImageFormat.Jpeg, quality: 90);

            return jpeg.ToArray();
        }
        finally
        {
            handle.Free();
        }
    }

    /// <summary>Blurs a frame the way a lens out of focus does, near enough: with a Gaussian, first along the rows, then down.</summary>
    internal static void Blur(byte[] pixels, int width, int height, float deviation)
    {
        int reach = (int)MathF.Ceiling(3 * deviation);
        float[] weights = [.. Enumerable.Range(-reach, (2 * reach) + 1)
            .Select(offset => MathF.Exp(-(offset * offset) / (2 * deviation * deviation)))];
        float total = weights.Sum();
        float[] across = new float[pixels.Length];

        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                float sum = 0;
                for (int offset = -reach; offset <= reach; offset++)
                {
                    sum += weights[offset + reach] * pixels[(y * width) + Math.Clamp(x + offset, 0, width - 1)];
                }

                across[(y * width) + x] = sum / total;
            }
        });
        Parallel.For(0, height, y =>
        {
            for (int x = 0; x < width; x++)
            {
                float sum = 0;
                for (int offset = -reach; offset <= reach; offset++)
                {
                    sum += weights[offset + reach] * across[(Math.Clamp(y + offset, 0, height - 1) * width) + x];
                }

                pixels[(y * width) + x] = (byte)MathF.Round(sum / total);
            }
        });
    }

    /// <summary>A PNG whose header claims a picture of the given size, with next to nothing behind it.</summary>
    internal static byte[] PngClaiming(int width, int height)
    {
        byte[] header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), height);
        header[8] = 8; // Bits per sample; the four zeros after it are greyscale, deflate, no filter, no interlace.

        using MemoryStream png = new();
        png.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]);
        WriteChunk("IHDR", header);
        WriteChunk("IDAT", [0x78, 0x9C, 0x03, 0x00, 0x00, 0x00, 0x00, 0x01]);
        WriteChunk("IEND", []);

        return png.ToArray();

        void WriteChunk(string type, byte[] data)
        {
            byte[] typed = [.. Encoding.ASCII.GetBytes(type), .. data];
            Span<byte> number = stackalloc byte[4];
            BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
            png.Write(number);
            png.Write(typed);
            BinaryPrimitives.WriteUInt32BigEndian(number, Crc32.Compute(typed));
            png.Write(number);
        }
    }

    /// <summary>Bytes that are not an image at all.</summary>
    internal static byte[] NotAnImage() => Encoding.UTF8.GetBytes("This file is text, whatever its extension claims.");

    /// <summary>Random bytes: gzip cannot shrink them, so the stored-as-is path is exercised.</summary>
    internal static byte[] Incompressible(int length)
    {
        byte[] content = new byte[length];
        new Random(length).NextBytes(content);

        return content;
    }

    /// <summary>Highly repetitive text: gzip shrinks it by orders of magnitude.</summary>
    internal static byte[] Compressible(int repetitions = 500)
        => Encoding.UTF8.GetBytes(
            string.Concat(Enumerable.Repeat("The quick brown fox jumps over the lazy dog. ", repetitions)));

    /// <summary>
    /// Shuffles the codes deterministically, so "any order" is tested with a specific, reproducible disorder
    /// rather than one that differs every run.
    /// </summary>
    internal static IReadOnlyList<string> Shuffled(IReadOnlyList<string> codes, int seed = 79)
    {
        List<string> shuffled = [.. codes];
        Random random = new(seed);
        for (int index = shuffled.Count - 1; index > 0; index--)
        {
            int swap = random.Next(index + 1);
            (shuffled[index], shuffled[swap]) = (shuffled[swap], shuffled[index]);
        }

        return shuffled;
    }

    /// <summary>Offers every code to the session, in the order given.</summary>
    internal static IReadOnlyList<AddCodeResult> AddAll(RecoverySession session, IEnumerable<string> codes)
    {
        List<AddCodeResult> results = [];
        foreach (string code in codes)
        {
            results.Add(session.AddCode(code));
        }

        return results;
    }

    /// <summary>Imports one image into the session from bytes.</summary>
    internal static ImageScanResult AddImage(RecoverySession session, byte[] image)
    {
        using MemoryStream stream = new(image);

        return session.AddImage(stream);
    }

    private static byte[] Encode(SKSurface surface, SKEncodedImageFormat format)
    {
        using SKImage image = surface.Snapshot();
        using SKData data = image.Encode(format, quality: 100);
        Assert.NotNull(data);

        return data.ToArray();
    }

    private static int PayloadMiddle(string code)
    {
        int payloadStart = 0;
        for (int field = 0; field < 4; field++)
        {
            payloadStart = code.IndexOf(HardCopyFormat.FieldSeparator, payloadStart) + 1;
            Assert.True(payloadStart > 0, $"'{code}' does not have five fields.");
        }

        return payloadStart + ((code.Length - payloadStart) / 2);
    }

    private static string FlipCharacter(string code, int position)
    {
        char[] characters = code.ToCharArray();
        characters[position] = characters[position] == 'A' ? 'B' : 'A';

        return new string(characters);
    }
}
