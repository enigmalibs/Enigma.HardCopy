using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.Desktop.UnitTests.TestDoubles;
using Enigma.HardCopy.TestSupport;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests.Services;

/// <summary>
/// From a file to its PDF: what is reported on the way, and what comes out.
/// </summary>
public sealed class BackupPdfBuilderTests
{
    private readonly FakePdfComposer _composer = new();
    private readonly List<BackupStage> _stages = [];

    [Fact]
    public async Task Build_ReportsBothStages_AndCountsWhatItMade()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(2_000);
        EncodedBackup expected = await BackupFixtures.EncodeAsync(content);

        BackupPdf pdf = await BuildAsync(content, TestContext.Current.CancellationToken);

        Assert.Equal([BackupStage.Encoding, BackupStage.Composing], _stages);
        Assert.Same(_composer.Pdf, pdf.Content);
        Assert.Equal(expected.Codes.Count, pdf.CodeCount);
        Assert.Equal(PageLayout.ForBackup(expected, PdfOptions.Default).PageCount, pdf.PageCount);
    }

    [Fact]
    public async Task ACancelWhileComposing_StopsTheBuild()
    {
        using CancellationTokenSource cancellation = new();
        _composer.OnCompose = _ => cancellation.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => BuildAsync([1, 2, 3], cancellation.Token));
    }

    [Fact]
    public async Task ABuildCancelledBeforehand_ComposesNothing()
    {
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => BuildAsync([1, 2, 3], new CancellationToken(canceled: true)));

        Assert.Equal(0, _composer.ComposeCount);
    }

    private Task<BackupPdf> BuildAsync(byte[] content, CancellationToken cancellationToken)
    {
        BackupPdfBuilder builder = new(
            new BackupEncoder(new FixedBackupIdGenerator(BackupFixtures.BackupId), TimeProvider.System),
            _composer);

        return builder.BuildAsync(
            content,
            "file.bin",
            EncodeOptions.FromPreset(ChunkSizePreset.Small),
            _stages.Add,
            cancellationToken);
    }
}
