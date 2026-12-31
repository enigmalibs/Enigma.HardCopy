using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Enigma.HardCopy.Core.UnitTests;

/// <summary>
/// The camera side of the decoding seam: a live frame's luminance goes in, the codes in view come out.
/// </summary>
public sealed class ImageDecoderFrameTests
{
    [Fact]
    public async Task ReadCodes_ASymbolInsideALargerPaddedFrame_ReadsIt()
    {
        EncodedBackup backup = await SmallBackupAsync();

        IReadOnlyList<string> codes = ReadCodes(RecoveryFixtures.ToLuminanceFrame(
            RecoveryFixtures.RenderSymbol(backup.Codes[1]),
            border: 120,
            rowPadding: 64));

        Assert.Equal([backup.Codes[1]], codes);
    }

    // A camera plane's buffer commonly ends at the last pixel of the last row rather than at its stride; a
    // reader that insisted on a full final stride would reject every such frame.
    [Fact]
    public async Task ReadCodes_AFrameWhoseLastRowIsUnpadded_ReadsIt()
    {
        EncodedBackup backup = await SmallBackupAsync();

        IReadOnlyList<string> codes = ReadCodes(RecoveryFixtures.ToLuminanceFrame(
            RecoveryFixtures.RenderSymbol(backup.Codes[0]),
            trimLastRow: true));

        Assert.Equal([backup.Codes[0]], codes);
    }

    [Fact]
    public async Task ReadCodes_SeveralSymbolsInView_ReadsEveryOne()
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync(
            RecoveryFixtures.Incompressible(1_500),
            options: EncodeOptions.FromPreset(ChunkSizePreset.Small));
        Assert.True(backup.Codes.Count >= 4);

        IReadOnlyList<string> codes = ReadCodes(RecoveryFixtures.ToLuminanceFrame(
            RecoveryFixtures.RenderPage(backup.Codes.Take(4).ToList(), columns: 2)));

        Assert.Equal(4, codes.Count);
        Assert.All(backup.Codes.Take(4), code => Assert.Contains(code, codes), throwIfEmpty: true);
    }

    // The default density is what a phone is pointed at most of the time, and its symbols are dense — well
    // past version 20 — at three pixels a module, roughly what a phone held over one code resolves.
    [Fact]
    public async Task ReadCodes_ADefaultDensitySymbol_ReadsIt()
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync(RecoveryFixtures.Incompressible(3_000));
        Assert.True(QrRenderer.GetVersion(backup.Codes[1]) > 20, "the fixture is not a dense symbol");

        IReadOnlyList<string> codes = ReadCodes(RecoveryFixtures.ToLuminanceFrame(
            RecoveryFixtures.RenderSymbol(backup.Codes[1], pixelsPerModule: 3)));

        Assert.Equal([backup.Codes[1]], codes);
    }

    // What a phone held over a printed page sees: the code it is pointed at, and around it others that the edge of the
    // frame cuts through. All of it is small, turned, tilted, a little soft and noisy. A live camera offers a new frame
    // several times a second, so a share of the frames is enough; none at all is what a user cannot get past.
    [Theory]
    [InlineData(ChunkSizePreset.Small, 2.5f, 0.8f)]
    [InlineData(ChunkSizePreset.Small, 3, 1.2f)]
    [InlineData(ChunkSizePreset.Small, 6, 1.2f)]
    [InlineData(ChunkSizePreset.Medium, 2.5f, 0.8f)]
    [InlineData(ChunkSizePreset.Medium, 3, 1.2f)]
    [InlineData(ChunkSizePreset.Medium, 6, 1.2f)]
    [InlineData(ChunkSizePreset.Large, 2.5f, 0.8f)]
    [InlineData(ChunkSizePreset.Large, 3, 1.2f)]
    [InlineData(ChunkSizePreset.Large, 6, 1.2f)]
    public async Task ReadCodes_APageUnderAPhone_ReadsTheCodeItIsPointedAt(
        ChunkSizePreset density,
        float pixelsPerModule,
        float blur)
    {
        const int renderedPixelsPerModule = 8;
        const int middle = 4;
        const int enough = 2;
        (float Degrees, float Tilt)[] hand =
            [(-8, 0.06f), (-5, 0.12f), (-3, 0.09f), (-1, 0.04f), (2, 0.13f), (4, 0.05f), (6, 0.11f), (9, 0.08f)];

        EncodedBackup backup = await RecoveryFixtures.EncodeAsync(
            RecoveryFixtures.Incompressible(16_000),
            options: EncodeOptions.FromPreset(density));
        List<string> page = backup.Codes.Skip(1).Take(9).ToList();
        Assert.Equal(9, page.Count);
        byte[] paper = RecoveryFixtures.RenderPage(page, columns: 3, renderedPixelsPerModule);

        // A frame takes far longer to make than to read, so no more are made than it takes.
        int read = hand
            .Where(pose => ReadCodes(RecoveryFixtures.Photograph(
                paper,
                renderedPixelsPerModule,
                pixelsPerModule,
                pose.Degrees,
                pose.Tilt,
                blur)).Contains(page[middle]))
            .Take(enough)
            .Count();

        Assert.True(read == enough, $"The code was read in only {read} of {hand.Length} frames.");
    }

    [Fact]
    public void ReadCodes_ABlankFrame_FindsNothing()
    {
        IReadOnlyList<string> codes = ReadCodes(RecoveryFixtures.ToLuminanceFrame(RecoveryFixtures.BlankImage()));

        Assert.Empty(codes);
    }

    [Fact]
    public async Task ReadCodes_FramesFedToASession_RecoverTheFile()
    {
        byte[] original = RecoveryFixtures.Incompressible(700);
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync(
            original,
            options: EncodeOptions.FromPreset(ChunkSizePreset.Small));
        RecoverySession session = new();

        foreach (string printed in RecoveryFixtures.Shuffled(backup.Codes))
        {
            foreach (string read in ReadCodes(RecoveryFixtures.ToLuminanceFrame(RecoveryFixtures.RenderSymbol(printed))))
            {
                Assert.True(session.AddCode(read).IsAccepted);
            }
        }

        AssemblyResult result = session.TryAssemble();
        Assert.Equal(AssemblyOutcome.Verified, result.Outcome);
        Assert.Equal(original, result.Content);
    }

    [Fact]
    public void ReadCodes_NullBuffer_Throws()
        => Assert.Throws<ArgumentNullException>(() => ImageDecoder.ReadCodes(null!, 10, 10, 10));

    [Theory]
    [InlineData(0, 10, 10)]
    [InlineData(-1, 10, 10)]
    [InlineData(10, 0, 10)]
    [InlineData(10, -1, 10)]
    [InlineData(10, 10, 9)]
    public void ReadCodes_ImpossibleDimensions_Throw(int width, int height, int rowStride)
        => Assert.Throws<ArgumentOutOfRangeException>(
            () => ImageDecoder.ReadCodes(new byte[1_000], width, height, rowStride));

    [Theory]
    [InlineData(10, 10, 10, 99)]
    [InlineData(10, 10, 16, 153)]
    public void ReadCodes_ABufferShorterThanTheFrame_Throws(int width, int height, int rowStride, int length)
    {
        ArgumentException thrown = Assert.Throws<ArgumentException>(
            () => ImageDecoder.ReadCodes(new byte[length], width, height, rowStride));

        Assert.Equal("luminance", thrown.ParamName);
    }

    [Fact]
    public void ReadCodes_ABufferOfExactlyTheMinimumLength_IsAccepted()
        => Assert.Empty(ImageDecoder.ReadCodes(FilledWhite((16 * 9) + 10), 10, 10, 16));

    /// <summary>A backup of two codes — the metadata block and one small data chunk.</summary>
    private static Task<EncodedBackup> SmallBackupAsync()
        => RecoveryFixtures.EncodeAsync(
            RecoveryFixtures.Incompressible(300),
            options: EncodeOptions.FromPreset(ChunkSizePreset.Small));

    private static IReadOnlyList<string> ReadCodes(LuminanceFrame frame)
        => ImageDecoder.ReadCodes(frame.Pixels, frame.Width, frame.Height, frame.RowStride);

    private static byte[] FilledWhite(int length)
    {
        byte[] pixels = new byte[length];
        Array.Fill(pixels, (byte)0xFF);

        return pixels;
    }
}
