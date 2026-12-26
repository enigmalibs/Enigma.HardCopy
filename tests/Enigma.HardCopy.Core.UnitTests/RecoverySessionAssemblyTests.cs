using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Enigma.HardCopy.TestSupport;
using Xunit;
using static Enigma.HardCopy.Core.UnitTests.RecoverySessionFixtures;

namespace Enigma.HardCopy.Core.UnitTests;

/// <summary>
/// What a recovery session will and will not rebuild from the codes it holds.
/// </summary>
public sealed class RecoverySessionAssemblyTests
{
    [Fact]
    public void TryAssemble_WithNoCodesAtAll_IsIncomplete()
    {
        AssemblyResult result = new RecoverySession().TryAssemble();

        Assert.Equal(AssemblyOutcome.Incomplete, result.Outcome);
        Assert.False(result.HashVerified);
        Assert.Null(result.Content);
        Assert.Null(result.Metadata);
        Assert.Null(result.Sha256Hex);
    }

    [Fact]
    public async Task TryAssemble_WithOneChunkMissing_IsIncompleteButKnowsTheFile()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();
        RecoveryFixtures.AddAll(session, backup.Codes.Where((_, index) => index != 3));

        AssemblyResult result = session.TryAssemble();

        Assert.Equal(AssemblyOutcome.Incomplete, result.Outcome);
        Assert.Null(result.Content);
        Assert.Equal(backup.Metadata, result.Metadata);
        Assert.Equal(new[] { 3 }, session.Status.MissingIndexes);
    }

    // Every chunk present and still not recoverable: without the metadata block there is no name to save
    // under, no way to know whether the bytes need decompressing, and nothing to verify them against.
    [Fact]
    public async Task TryAssemble_WithEveryChunkButNoMetadataBlock_IsIncomplete()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();
        RecoveryFixtures.AddAll(session, backup.Codes.Skip(1));

        AssemblyResult result = session.TryAssemble();

        Assert.Equal(AssemblyOutcome.Incomplete, result.Outcome);
        Assert.Null(result.Metadata);
        Assert.Empty(session.Status.MissingIndexes);
        Assert.False(session.Status.IsComplete);
    }

    [Fact]
    public async Task TryAssemble_Complete_ReturnsTheFileAndVerifiesItsHash()
    {
        byte[] content = RecoveryFixtures.Incompressible(FixtureSizeInBytes);
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync(content);
        RecoverySession session = new();
        RecoveryFixtures.AddAll(session, backup.Codes);

        AssemblyResult result = session.TryAssemble();

        Assert.Equal(AssemblyOutcome.Verified, result.Outcome);
        Assert.True(result.HashVerified);
        Assert.Equal(content, result.Content);
        Assert.Equal(RecoveryFixtures.Sha256Hex(content), result.Sha256Hex);
        Assert.Equal(backup.Metadata, result.Metadata);
    }

    [Fact]
    public async Task TryAssemble_ACompressedBackup_IsDecompressedFirst()
    {
        byte[] content = RecoveryFixtures.Compressible();
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync(content);
        Assert.True(backup.Metadata.IsCompressed, "the fixture must take the compressed path");
        RecoverySession session = new();
        RecoveryFixtures.AddAll(session, backup.Codes);

        AssemblyResult result = session.TryAssemble();

        Assert.Equal(AssemblyOutcome.Verified, result.Outcome);
        Assert.Equal(content, result.Content);
    }

    [Fact]
    public async Task TryAssemble_ABackupOfAnEmptyFile_IsCompleteFromTheMetadataBlockAlone()
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync([]);
        RecoverySession session = new();

        Assert.True(session.AddCode(backup.Codes[0]).IsAccepted);

        RecoveryStatus status = session.Status;
        Assert.Equal(0, status.TotalChunks);
        Assert.True(status.IsComplete);
        Assert.Empty(status.MissingIndexes);
        AssemblyResult result = session.TryAssemble();
        Assert.Equal(AssemblyOutcome.Verified, result.Outcome);
        Assert.Empty(result.Content!);
    }

    [Fact]
    public async Task TryAssemble_Twice_GivesTheSameAnswer()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();
        RecoveryFixtures.AddAll(session, backup.Codes);

        AssemblyResult first = session.TryAssemble();
        AssemblyResult second = session.TryAssemble();

        Assert.Equal(first.Outcome, second.Outcome);
        Assert.Equal(first.Content, second.Content);
        Assert.Equal(first.Sha256Hex, second.Sha256Hex);
    }

    // The end-to-end check, and the only one that can catch a chunk that passed its own CRC yet is not the
    // chunk that belongs at that index. The bytes are still returned: PHASE05's "save anyway" needs them.
    [Fact]
    public void TryAssemble_WithAWrongRecordedHash_IsAMismatchAndStillHandsBackTheBytes()
    {
        byte[] content = RecoveryFixtures.Incompressible(3_000);
        IReadOnlyList<string> codes = RecoveryFixtures.Fabricate(
            RecoveryFixtures.Metadata(content, sha256Hex: new string('0', 64)),
            content);
        RecoverySession session = new();
        RecoveryFixtures.AddAll(session, codes);

        AssemblyResult result = session.TryAssemble();

        Assert.Equal(AssemblyOutcome.HashMismatch, result.Outcome);
        Assert.False(result.HashVerified);
        Assert.Equal(content, result.Content);
        Assert.Equal(RecoveryFixtures.Sha256Hex(content), result.Sha256Hex);
    }

    [Fact]
    public void TryAssemble_WhenTheCompressedFlagLies_IsADecompressionFailure()
    {
        byte[] content = RecoveryFixtures.Incompressible(3_000);
        IReadOnlyList<string> codes = RecoveryFixtures.Fabricate(
            RecoveryFixtures.Metadata(content, isCompressed: true),
            content);
        RecoverySession session = new();
        RecoveryFixtures.AddAll(session, codes);

        AssemblyResult result = session.TryAssemble();

        Assert.Equal(AssemblyOutcome.DecompressionFailed, result.Outcome);
        Assert.Null(result.Content);
        Assert.NotNull(result.Metadata);
    }

    // A gzip stream that expands past the size the metadata block records is refused before it is
    // materialized, so a damaged or deliberately crafted backup cannot be decompressed into memory without
    // limit.
    [Fact]
    public void TryAssemble_WhenTheStreamExpandsPastTheRecordedSize_IsADecompressionFailure()
    {
        byte[] content = RecoveryFixtures.Incompressible(4_000);
        IReadOnlyList<string> codes = RecoveryFixtures.Fabricate(
            RecoveryFixtures.Metadata(content, isCompressed: true, originalSizeInBytes: 100),
            RecoveryFixtures.Gzip(content));
        RecoverySession session = new();
        RecoveryFixtures.AddAll(session, codes);

        AssemblyResult result = session.TryAssemble();

        Assert.Equal(AssemblyOutcome.DecompressionFailed, result.Outcome);
        Assert.Null(result.Content);
    }

    // The opposite direction is deliberately not a decompression failure: a stream shorter than the recorded
    // size is materialized — it costs nothing — and reported as the hash mismatch it is, which is the more
    // precise thing to say about it.
    [Fact]
    public void TryAssemble_WhenTheStreamIsShorterThanRecorded_IsAHashMismatch()
    {
        byte[] content = RecoveryFixtures.Incompressible(3_000);
        IReadOnlyList<string> codes = RecoveryFixtures.Fabricate(
            RecoveryFixtures.Metadata(content, isCompressed: true),
            RecoveryFixtures.Gzip([1, 2, 3]));
        RecoverySession session = new();
        RecoveryFixtures.AddAll(session, codes);

        AssemblyResult result = session.TryAssemble();

        Assert.Equal(AssemblyOutcome.HashMismatch, result.Outcome);
        Assert.Equal(new byte[] { 1, 2, 3 }, result.Content);
    }

    // Format version 1 never sets the encryption flag, so a backup that has it set was written by something
    // that can do more than this build can undo. Handing back what is presumably ciphertext as a recovered
    // file would be worse than refusing.
    [Fact]
    public void TryAssemble_WhenTheEncryptionFlagIsSet_RefusesToRecover()
    {
        byte[] content = RecoveryFixtures.Incompressible(2_000);
        IReadOnlyList<string> codes = RecoveryFixtures.Fabricate(
            RecoveryFixtures.Metadata(content, isEncrypted: true),
            content);
        RecoverySession session = new();
        RecoveryFixtures.AddAll(session, codes);

        Assert.True(session.Status.IsComplete, "every code is present — the refusal is about the flag, not the codes");
        AssemblyResult result = session.TryAssemble();

        Assert.Equal(AssemblyOutcome.EncryptionUnsupported, result.Outcome);
        Assert.False(result.HashVerified);
        Assert.Null(result.Content);
        Assert.True(result.Metadata?.IsEncrypted);
    }
}
