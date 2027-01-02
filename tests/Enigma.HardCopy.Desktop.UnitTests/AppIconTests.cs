using System;
using System.Buffers.Binary;
using System.Globalization;
using System.IO;
using System.Linq;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests;

/// <summary>
/// Pins the application icon to the branding set: the ten-frame <c>app.ico</c> the executable and the window
/// carry, the PNGs the title bar and the About dialog show, the Linux installer's PNGs, and the copy of the icon written
/// beside the executable. Every PNG is one of the icon's own frames, so the copies cannot drift apart.
/// </summary>
/// <remarks>
/// Headers only, read straight from the bytes: decoding an image would need Avalonia's platform, and the frame
/// list and the PNG's size are what a wrong file would get wrong.
/// </remarks>
public sealed class AppIconTests
{
    private static readonly int[] ExpectedFrameSizes = [16, 20, 24, 32, 40, 48, 64, 96, 128, 256];

    private static readonly byte[] PngSignature = [0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A];

    [Fact]
    public void AppIco_HoldsTheTenBrandingFrames_EachAPng()
    {
        byte[] ico = File.ReadAllBytes(RepositoryRoot.Combine("src/Enigma.HardCopy.Desktop/Assets/app.ico"));

        Assert.Equal(0, BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(0)));
        Assert.Equal(1, BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(2)));
        int count = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(4));

        int[] sizes = new int[count];
        for (int i = 0; i < count; i++)
        {
            ReadOnlySpan<byte> entry = ico.AsSpan(6 + (16 * i), 16);

            // A width byte of 0 means 256: the field is one byte wide.
            sizes[i] = entry[0] == 0 ? 256 : entry[0];
            Assert.Equal(entry[0], entry[1]);

            int offset = (int)BinaryPrimitives.ReadUInt32LittleEndian(entry[12..]);
            Assert.True(ico.AsSpan(offset).StartsWith(PngSignature), $"The {sizes[i]} px frame is not a PNG.");
        }

        Assert.Equal(ExpectedFrameSizes, sizes.Order());
    }

    [Fact]
    public void AppPng_IsTheIconsLargestFrame_At256Pixels()
    {
        byte[] png = File.ReadAllBytes(RepositoryRoot.Combine("src/Enigma.HardCopy.Desktop/Assets/app-256.png"));

        Assert.True(png.AsSpan().StartsWith(PngSignature));

        // IHDR is always the first chunk: width and height follow its 4-byte length and 4-byte type.
        Assert.Equal(256u, BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(16)));
        Assert.Equal(256u, BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(20)));
    }

    [Fact]
    public void AppPng_IsTheIcosOwn256Frame_ByteForByte()
    {
        byte[] png = File.ReadAllBytes(RepositoryRoot.Combine("src/Enigma.HardCopy.Desktop/Assets/app-256.png"));

        Assert.Equal(IcoFrame(256), png);
    }

    [Fact]
    public void TheTitleBarsPng_IsTheIcosOwn40Frame_ByteForByte()
    {
        byte[] png = File.ReadAllBytes(RepositoryRoot.Combine("src/Enigma.HardCopy.Desktop/Assets/app-40.png"));

        Assert.Equal(IcoFrame(40), png);
    }

    /// <summary>
    /// The Linux installer's PNGs are the same artwork as the executable's icon: a new icon set copied in part would
    /// otherwise give the launcher one icon and the window another, and every size would still be right.
    /// </summary>
    [Fact]
    public void EveryLinuxIcon_IsTheIcosFrameOfItsSize_ByteForByte()
    {
        string[] icons = Directory.GetFiles(RepositoryRoot.Combine("packaging/linux/icons"), "enigma-hardcopy-*.png");

        Assert.NotEmpty(icons);
        foreach (string icon in icons)
        {
            int size = int.Parse(Path.GetFileNameWithoutExtension(icon)["enigma-hardcopy-".Length..], CultureInfo.InvariantCulture);

            Assert.True(IcoFrame(size).AsSpan().SequenceEqual(File.ReadAllBytes(icon)), $"{Path.GetFileName(icon)} is not the {size} px frame of app.ico.");
        }
    }

    [Fact]
    public void AppIco_IsCopiedToTheOutputDirectory_ByteForByte()
    {
        // The app's CopyToOutputDirectory item flows to this referencing project's output, so the copy that
        // lands beside the test assembly is the one that lands beside the executable.
        string copy = Path.Combine(AppContext.BaseDirectory, "app.ico");

        Assert.True(File.Exists(copy), $"No app.ico in {AppContext.BaseDirectory}.");
        Assert.Equal(
            File.ReadAllBytes(RepositoryRoot.Combine("src/Enigma.HardCopy.Desktop/Assets/app.ico")),
            File.ReadAllBytes(copy));
    }

    /// <summary>The bytes of <c>app.ico</c>'s frame at <paramref name="size"/> pixels, a whole PNG file.</summary>
    private static byte[] IcoFrame(int size)
    {
        byte[] ico = File.ReadAllBytes(RepositoryRoot.Combine("src/Enigma.HardCopy.Desktop/Assets/app.ico"));
        int count = BinaryPrimitives.ReadUInt16LittleEndian(ico.AsSpan(4));

        for (int i = 0; i < count; i++)
        {
            ReadOnlySpan<byte> entry = ico.AsSpan(6 + (16 * i), 16);

            if ((entry[0] == 0 ? 256 : entry[0]) == size)
            {
                int length = (int)BinaryPrimitives.ReadUInt32LittleEndian(entry[8..]);
                int offset = (int)BinaryPrimitives.ReadUInt32LittleEndian(entry[12..]);
                return ico.AsSpan(offset, length).ToArray();
            }
        }

        throw new InvalidOperationException($"app.ico has no {size} px frame.");
    }
}
