using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Enigma.HardCopy.Core.UnitTests;

/// <summary>One printed sheet full of codes, scanned in the ways it may come back.</summary>
public sealed class PrintedSheetTests
{
    // The page is the same, and so is the way it is read; only the number of pixels differs. ZXing alone fails on a perfect
    // scan at some of these resolutions, because it measures the size of a large symbol slightly wrong.
    [Theory]
    [InlineData(ChunkSizePreset.Small, 200)]
    [InlineData(ChunkSizePreset.Small, 250)]
    [InlineData(ChunkSizePreset.Small, 350)]
    [InlineData(ChunkSizePreset.Small, 450)]
    [InlineData(ChunkSizePreset.Small, 600)]
    [InlineData(ChunkSizePreset.Medium, 200)]
    [InlineData(ChunkSizePreset.Medium, 250)]
    [InlineData(ChunkSizePreset.Medium, 350)]
    [InlineData(ChunkSizePreset.Medium, 450)]
    [InlineData(ChunkSizePreset.Medium, 600)]
    [InlineData(ChunkSizePreset.Large, 200)]
    [InlineData(ChunkSizePreset.Large, 250)]
    [InlineData(ChunkSizePreset.Large, 350)]
    [InlineData(ChunkSizePreset.Large, 450)]
    [InlineData(ChunkSizePreset.Large, 600)]
    public async Task Read_APerfectScan_GivesEveryCode_AtAnyResolution(ChunkSizePreset preset, int dpi)
    {
        (byte[] pdf, IReadOnlyList<string> printed) = await PrintSheetAsync(preset);

        Assert.Equal(printed, Read(PaperScanner.ScanSheet(pdf, page: 0, dpi)));
    }

    // Three pixels to a module or fewer, or an ordinary scan that is a little soft. Each lies crooked in its own way.
    [Theory]
    [InlineData(ChunkSizePreset.Small, 200, 1, 0.5f)]
    [InlineData(ChunkSizePreset.Medium, 200, -2.5f, 0.8f)]
    [InlineData(ChunkSizePreset.Large, 200, 2.5f, 0.5f)]
    [InlineData(ChunkSizePreset.Small, 300, -5, 0.8f)]
    [InlineData(ChunkSizePreset.Medium, 300, 5, 1.2f)]
    [InlineData(ChunkSizePreset.Large, 300, -1, 0.8f)]
    public async Task Read_AnOrdinaryScan_GivesEveryCode(ChunkSizePreset preset, int dpi, float degrees, float blur)
    {
        (byte[] pdf, IReadOnlyList<string> printed) = await PrintSheetAsync(preset);

        Assert.Equal(printed, Read(PaperScanner.ScanSheetBadly(pdf, page: 0, dpi, degrees, blur)));
    }

    /// <summary>Prints one full sheet.</summary>
    /// <returns>The document, and the codes on its first sheet in the order of their text.</returns>
    private static async Task<(byte[] Pdf, IReadOnlyList<string> Printed)> PrintSheetAsync(ChunkSizePreset preset)
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync(
            RecoveryFixtures.Incompressible(11_000),
            options: EncodeOptions.FromPreset(preset));
        int count = PageLayout.ForBackup(backup).GetCodeCountOnPage(1);

        byte[] pdf = new PdfComposer().Compose(backup, null, TestContext.Current.CancellationToken);

        return (pdf, InOrder(backup.Codes.Take(count)));
    }

    /// <summary>Reads a picture; a code that is read twice counts twice.</summary>
    private static IReadOnlyList<string> Read(byte[] picture)
    {
        using MemoryStream stream = new(picture);
        Assert.True(ImageDecoder.TryReadCodes(stream, out IReadOnlyList<string>? codes));

        return InOrder(codes);
    }

    private static IReadOnlyList<string> InOrder(IEnumerable<string> codes) => [.. codes.Order(StringComparer.Ordinal)];
}
