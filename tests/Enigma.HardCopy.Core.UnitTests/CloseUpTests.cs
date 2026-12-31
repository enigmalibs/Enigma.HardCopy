using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace Enigma.HardCopy.Core.UnitTests;

/// <summary>
/// What a user does about the one code a scan did not give: photograph it from close by. The code is large in the picture then,
/// a little turned and tilted, and there may be others around it.
/// </summary>
public sealed class CloseUpTests
{
    private const int RenderedPixelsPerModule = 4;

    [Theory]
    [InlineData(ChunkSizePreset.Small, 4, 2, 0.05f)]
    [InlineData(ChunkSizePreset.Medium, 4, 2, 0.05f)]
    [InlineData(ChunkSizePreset.Large, 4, 2, 0.05f)]
    [InlineData(ChunkSizePreset.Small, 16, -4, 0.1f)]
    [InlineData(ChunkSizePreset.Medium, 16, 2, 0.05f)]
    [InlineData(ChunkSizePreset.Large, 16, 2, 0.05f)]
    public async Task TryReadCodes_APhotographOfOneCode_ReadsIt(
        ChunkSizePreset density,
        float pixelsPerModule,
        float degrees,
        float tilt)
    {
        string code = (await PageAsync(density))[0];

        LuminanceFrame photograph = Photograph([code], codesAcross: 1.12f, pixelsPerModule, degrees, tilt);

        Assert.Equal([code], Import(photograph));
    }

    // At its full size the picture gives some of them, which must not be the end of it.
    [Fact]
    public async Task TryReadCodes_APhotographOfFourCodes_ReadsEveryOne()
    {
        IReadOnlyList<string> codes = [.. (await PageAsync(ChunkSizePreset.Medium)).Take(4)];

        LuminanceFrame photograph = Photograph(codes, codesAcross: 2.3f, pixelsPerModule: 11, degrees: -4, tilt: 0.1f);

        Assert.Equal(codes.Order(StringComparer.Ordinal), Import(photograph).Order(StringComparer.Ordinal));
    }

    // The live camera, held so close that one code fills the height of the frame.
    [Theory]
    [InlineData(ChunkSizePreset.Small, 10)]
    [InlineData(ChunkSizePreset.Medium, 7)]
    [InlineData(ChunkSizePreset.Large, 6)]
    public async Task ReadCodes_APhoneHeldCloseToOneCode_ReadsIt(ChunkSizePreset density, float pixelsPerModule)
    {
        string code = (await PageAsync(density))[0];

        LuminanceFrame frame = RecoveryFixtures.Photograph(
            RecoveryFixtures.RenderSymbol(code, RenderedPixelsPerModule),
            RenderedPixelsPerModule,
            pixelsPerModule,
            degrees: 2,
            tilt: 0.05f,
            blur: 0.8f);

        Assert.Equal([code], ImageDecoder.ReadCodes(frame.Pixels, frame.Width, frame.Height, frame.RowStride));
    }

    private static LuminanceFrame Photograph(
        IReadOnlyList<string> codes,
        float codesAcross,
        float pixelsPerModule,
        float degrees,
        float tilt)
    {
        int side = (int)(QrRenderer.Render(codes[0]).ModulesPerSide * pixelsPerModule * codesAcross);

        return RecoveryFixtures.Photograph(
            codes.Count == 1
                ? RecoveryFixtures.RenderSymbol(codes[0], RenderedPixelsPerModule)
                : RecoveryFixtures.RenderPage(codes, columns: 2, RenderedPixelsPerModule),
            RenderedPixelsPerModule,
            pixelsPerModule,
            degrees,
            tilt,
            blur: Math.Max(0.8f, pixelsPerModule / 7), // The larger the picture, the more pixels the same softness covers.
            width: side,
            height: side);
    }

    private static IReadOnlyList<string> Import(LuminanceFrame photograph)
    {
        using MemoryStream image = new(RecoveryFixtures.ToJpeg(photograph));
        Assert.True(ImageDecoder.TryReadCodes(image, out IReadOnlyList<string>? codes));

        return codes;
    }

    /// <summary>Full data codes, as large as they get at a density.</summary>
    private static async Task<IReadOnlyList<string>> PageAsync(ChunkSizePreset density)
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync(
            RecoveryFixtures.Incompressible(5 * (int)density),
            options: EncodeOptions.FromPreset(density));

        return [.. backup.Codes.Skip(1).Take(4)];
    }
}
