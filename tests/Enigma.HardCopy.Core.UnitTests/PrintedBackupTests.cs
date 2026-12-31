using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace Enigma.HardCopy.Core.UnitTests;

/// <summary>
/// A file, from its PDF back to its bytes: the sheets are scanned from the very document a user prints, so a change in how a
/// symbol is placed, scaled or stored in it shows here.
/// </summary>
public sealed class PrintedBackupTests
{
    /// <summary>What most scanners are set to.</summary>
    private const int UsualDpi = 300;

    [Theory]
    [InlineData(ChunkSizePreset.Small)]
    [InlineData(ChunkSizePreset.Medium)]
    [InlineData(ChunkSizePreset.Large)]
    public async Task Recover_FromTheScannedPdf_RebuildsTheFile(ChunkSizePreset preset)
    {
        // More than one sheet at every density: the first one is laid out differently from the others.
        byte[] content = RecoveryFixtures.Incompressible(15_000);
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync(content, options: EncodeOptions.FromPreset(preset));
        PageLayout layout = PageLayout.ForBackup(backup);
        RecoverySession session = new();

        IReadOnlyList<byte[]> sheets = PaperScanner.Scan(Compose(backup), UsualDpi);

        Assert.True(sheets.Count > 1);
        Assert.Equal(layout.PageCount, sheets.Count);
        for (int index = 0; index < sheets.Count; index++)
        {
            ImageScanResult result = RecoveryFixtures.AddImage(session, sheets[index]);

            Assert.Equal(layout.GetCodeCountOnPage(index + 1), result.AcceptedCount);
        }

        AssemblyResult assembled = session.TryAssemble();
        Assert.Equal(AssemblyOutcome.Verified, assembled.Outcome);
        Assert.Equal(content, assembled.Content);
        Assert.Equal(backup.Metadata, assembled.Metadata);
    }

    [Fact]
    public async Task Recover_AnEmptyFile_FromItsOneSheet()
    {
        byte[] content = [];
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync(content);
        RecoverySession session = new();

        RecoveryFixtures.AddImage(session, Assert.Single(PaperScanner.Scan(Compose(backup), UsualDpi)));

        AssemblyResult assembled = session.TryAssemble();
        Assert.Equal(AssemblyOutcome.Verified, assembled.Outcome);
        Assert.Equal(content, assembled.Content);
    }

    private static byte[] Compose(EncodedBackup backup)
        => new PdfComposer().Compose(backup, null, TestContext.Current.CancellationToken);
}
