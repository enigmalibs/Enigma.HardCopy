using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Recovery;
using Enigma.HardCopy.UI.Resources;
using Microsoft.Extensions.Logging;
using Xunit;

namespace Enigma.HardCopy.UI.UnitTests.Recovery;

/// <summary>
/// What both recovery pages show of a recovery.
/// </summary>
public sealed class RecoveryProgressTests
{
    private readonly RecordingLogger<RecoveryProgress> _logger = new();
    private readonly RecoveryProgress _progress;

    public RecoveryProgressTests() => _progress = new RecoveryProgress(RecoveryFixtures.Wording, _logger);

    // The log is what a user sends along with a question. It must not tell what they back up.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ARebuiltFile_IsLoggedOnce_WithCountsOnly(bool verified)
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync();
        Add([verified ? backup.Codes[0] : RecoveryFixtures.WrongHashCode(backup), .. backup.Codes.Skip(1)]);

        AssemblyResult result = await _progress.AssembleAsync(TestContext.Current.CancellationToken);

        Assert.Equal(verified, result.HashVerified);
        (LogLevel level, string message) = Assert.Single(_logger.Entries);
        Assert.Equal(LogLevel.Information, level);
        Assert.Equal(
            $"A file was rebuilt from {backup.Codes.Count} codes; its hash matches the recorded one: {verified}.",
            message);
    }

    [Fact]
    public async Task AnIncompleteRecovery_IsNotLoggedAsARebuiltFile()
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync();
        Add(backup.Codes[0]);

        await _progress.AssembleAsync(TestContext.Current.CancellationToken);

        Assert.Empty(_logger.Entries);
    }

    // A name with nothing usable in it: the page shows what the save will suggest, not an empty line.
    [Fact]
    public async Task ABackupWithoutAUsableName_ShowsTheDefaultOne()
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync();

        Add(BackupFixtures.MetadataCodeWith(backup, backup.Metadata with { FileName = ".." }));

        Assert.Equal(RecoveryFixtures.Wording.DefaultFileName, _progress.FileName);
    }

    [Fact]
    public void BeforeAnyCode_NothingIsKnown()
    {
        Assert.False(_progress.HasAnyCode);
        Assert.Null(_progress.BackupId);
        Assert.Null(_progress.FileName);
        Assert.Null(_progress.FileSizeText);
        Assert.Null(_progress.TotalChunks);
        Assert.Equal("codes unknown", _progress.CodesText);
        Assert.Equal("missing unknown", _progress.MissingText);
        Assert.False(_progress.HasMissing);
        Assert.Equal(0d, _progress.ProgressPercent);
        Assert.False(_progress.IsComplete);
        Assert.Null(_progress.ConflictingIndex);
    }

    [Fact]
    public async Task SomeCodes_ShowWhatIsInAndWhatIsMissing()
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync();
        int total = backup.Codes.Count - 1;

        Add(backup.Codes[2]);

        Assert.Equal(backup.BackupId, _progress.BackupId);
        Assert.Equal($"1 of {total}", _progress.CodesText);
        Assert.Equal($"1, 3, {total}", _progress.MissingText);
        Assert.Equal(100d / (total + 1), _progress.ProgressPercent, precision: 6);

        Add(backup.Codes[0]);

        Assert.Equal(RecoveryFixtures.FileName, _progress.FileName);
        Assert.Equal(backup.Metadata.Sha256Hex, _progress.ExpectedSha256);
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, UiStrings.FileSizeFormat, RecoveryFixtures.Content.Length),
            _progress.FileSizeText);
    }

    // The metadata code is one code more: the file cannot be rebuilt without it.
    [Fact]
    public async Task EveryDataCode_IsNotAHundredPercent_UntilTheMetadataCodeIsIn()
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync();

        Add([.. backup.Codes.Skip(1)]);
        Assert.Equal("missing none", _progress.MissingText);
        Assert.True(_progress.ProgressPercent < 100d);
        Assert.False(_progress.IsComplete);

        Add(backup.Codes[0]);
        Assert.Equal(100d, _progress.ProgressPercent);
        Assert.True(_progress.IsComplete);
    }

    // The snapshot lists the first thousand only, and what it does not list still counts.
    [Fact]
    public void ManyMissingCodes_AreCountedInFull()
    {
        byte[] payload = [1, 2, 3];
        Add(HeaderCodec.FormatCode(
            new CodeHeader("ABCD", 1, HardCopyFormat.MaxChunkCount, Crc32.Compute(payload)),
            Base32.Encode(payload)));

        int unlisted = HardCopyFormat.MaxChunkCount - 1 - RecoveryStatus.MaxListedMissingIndexes;
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, UiStrings.MissingOverflowFormat, "2–1001", unlisted),
            _progress.MissingText);
    }

    [Fact]
    public async Task Assemble_ReturnsTheFile_AndKeepsNothingOfIt()
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync();
        Add([.. backup.Codes]);

        AssemblyResult result = await _progress.AssembleAsync(TestContext.Current.CancellationToken);

        Assert.True(result.HashVerified);
        Assert.Equal(RecoveryFixtures.Content, result.Content);
        Assert.False(_progress.HasUnverified);
        Assert.Throws<ArgumentException>(() => _progress.HoldUnverified(result));
    }

    [Fact]
    public async Task AnUnverifiedFile_IsHeldUntilItIsDiscarded()
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync();
        Add([RecoveryFixtures.WrongHashCode(backup), .. backup.Codes.Skip(1)]);
        AssemblyResult result = await _progress.AssembleAsync(TestContext.Current.CancellationToken);
        List<string?> changed = [];
        _progress.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        _progress.HoldUnverified(result);
        Assert.Same(result, _progress.Unverified);

        _progress.DiscardUnverified();
        Assert.False(_progress.HasUnverified);
        Assert.Equal(2, changed.Count(name => name == nameof(RecoveryProgress.HasUnverified)));
    }

    [Fact]
    public async Task AConflict_IsSettledOneWayOrTheOther()
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync();
        Add(RecoveryFixtures.Code(backup, 1, [9, 9]), RecoveryFixtures.Code(backup, 2, [9, 9]));
        Add([.. backup.Codes]);
        Assert.Equal(1, _progress.ConflictingIndex);

        _progress.UseNewCode();
        Assert.Equal(2, _progress.ConflictingIndex);

        _progress.KeepFirstCode();
        Assert.Null(_progress.ConflictingIndex);
        Assert.Equal(AssemblyOutcome.HashMismatch, (await _progress.AssembleAsync(TestContext.Current.CancellationToken)).Outcome);

        // Neither does anything once there is nothing to settle.
        _progress.UseNewCode();
        _progress.KeepFirstCode();
        Assert.True(_progress.IsComplete);
    }

    [Fact]
    public async Task Reset_ForgetsEverything()
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync();
        Add([RecoveryFixtures.WrongHashCode(backup), .. backup.Codes.Skip(1)]);
        _progress.HoldUnverified(await _progress.AssembleAsync(TestContext.Current.CancellationToken));

        _progress.Reset();

        Assert.False(_progress.HasAnyCode);
        Assert.False(_progress.HasUnverified);
        Assert.Equal("codes unknown", _progress.CodesText);
    }

    [Fact]
    public async Task AddImage_ReadsTheCodes_UnlessItIsCancelledFirst()
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync();
        byte[] image = QrRenderer.Render(backup.Codes[0]).Png;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _progress.AddImageAsync(image, new CancellationToken(canceled: true)));
        Assert.False(_progress.HasAnyCode);

        ImageScanResult scan = await _progress.AddImageAsync(image, TestContext.Current.CancellationToken);
        _progress.Refresh();

        Assert.Equal(1, scan.AcceptedCount);
        Assert.True(_progress.HasMetadata);
    }

    [Fact]
    public async Task Assemble_CancelledFirst_ChangesNothing()
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync();
        Add([.. backup.Codes]);
        List<string?> changes = [];
        _progress.PropertyChanged += (_, change) => changes.Add(change.PropertyName);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _progress.AssembleAsync(new CancellationToken(canceled: true)));
        Assert.Empty(changes);
        Assert.Empty(_logger.Entries);

        AssemblyResult result = await _progress.AssembleAsync(TestContext.Current.CancellationToken);
        Assert.True(result.HashVerified);
    }

    private void Add(params string[] codes)
    {
        foreach (string code in codes)
        {
            _progress.AddCode(code);
        }

        _progress.Refresh();
    }
}
