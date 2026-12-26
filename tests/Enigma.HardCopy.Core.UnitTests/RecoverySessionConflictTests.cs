using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Enigma.HardCopy.TestSupport;
using Xunit;
using static Enigma.HardCopy.Core.UnitTests.RecoverySessionFixtures;

namespace Enigma.HardCopy.Core.UnitTests;

/// <summary>
/// Codes the recovery session already holds: repeats, contradictions, and how a contradiction is settled.
/// </summary>
public sealed class RecoverySessionConflictTests
{
    [Fact]
    public async Task AddCode_TheSameChunkTwice_IsADuplicateAndChangesNothing()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();
        session.AddCode(backup.Codes[2]);

        AddCodeResult result = session.AddCode(backup.Codes[2]);

        Assert.Equal(AddCodeResult.Duplicate(2), result);
        Assert.True(result.IsHeld);
        Assert.False(result.IsAccepted);
        Assert.Equal(1, session.Status.ReceivedChunks);
    }

    [Fact]
    public async Task AddCode_TheMetadataBlockTwice_IsADuplicate()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();
        session.AddCode(backup.Codes[0]);

        AddCodeResult result = session.AddCode(backup.Codes[0]);

        Assert.Equal(AddCodeResult.Duplicate(HardCopyFormat.MetadataIndex), result);
        Assert.Equal(backup.Metadata, session.Status.Metadata);
    }

    // A conflict is the one case where two codes agree on which index they are and disagree on what it
    // holds. The code already in the session wins: it has been through the same checks the new one just
    // failed to contradict, and overwriting it would lose a chunk that may well be the good one.
    [Fact]
    public async Task AddCode_TheSameIndexWithDifferentBytes_IsAConflictAndTheHeldChunkSurvives()
    {
        EncodedBackup backup = await BackupAsync();
        int total = backup.Codes.Count - 1;
        RecoverySession session = new();
        session.AddCode(backup.Codes[1]);

        AddCodeResult result = session.AddCode(
            RecoveryFixtures.Code(backup.BackupId, 1, total, [9, 9, 9]));

        Assert.Equal(AddCodeResult.Conflict(1), result);
        Assert.Equal(1, session.Status.ReceivedChunks);

        // The proof that the impostor was not stored: the rest of the backup still assembles and verifies.
        RecoveryFixtures.AddAll(session, backup.Codes);
        Assert.True(session.TryAssemble().HashVerified);
    }

    [Fact]
    public async Task AddCode_ASecondDifferentMetadataBlock_IsAConflict()
    {
        EncodedBackup backup = await BackupAsync();
        int total = backup.Codes.Count - 1;
        RecoverySession session = new();
        session.AddCode(backup.Codes[0]);

        string rival = RecoveryFixtures.Code(
            backup.BackupId,
            HardCopyFormat.MetadataIndex,
            total,
            Encoding.UTF8.GetBytes(
                BackupMetadataCodec.Format(backup.Metadata with { FileName = "something-else.bin" })));
        AddCodeResult result = session.AddCode(rival);

        Assert.Equal(AddCodeResult.Conflict(HardCopyFormat.MetadataIndex), result);
        Assert.Equal(RecoveryFixtures.FileName, session.Status.Metadata?.FileName);
    }

    // The CRC-32 covers a code's payload, not its header, so a mistyped total is damage no checksum catches.
    // Accepting it would leave the session waiting for chunks that do not exist, or believing it is complete
    // when it is not.
    [Fact]
    public async Task AddCode_ADifferentChunkTotal_IsAConflict()
    {
        EncodedBackup backup = await BackupAsync();
        int total = backup.Codes.Count - 1;
        RecoverySession session = new();
        session.AddCode(backup.Codes[1]);

        AddCodeResult result = session.AddCode(
            RecoveryFixtures.Code(backup.BackupId, 2, total + 1, [1, 2, 3]));

        Assert.Equal(AddCodeResult.Conflict(2), result);
        Assert.Equal(total, session.Status.TotalChunks);
        Assert.Equal(1, session.Status.ReceivedChunks);
    }

    // The first code to arrive used to fix the total, and every right code after it was refused.
    [Fact]
    public async Task AddCode_AWrongTotalFirst_IsOutvotedAndTheRecoveryVerifies()
    {
        byte[] content = RecoveryFixtures.Incompressible(3_000);
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync(content);
        int total = backup.Codes.Count - 1;
        RecoverySession session = new();
        session.AddCode(Renumber(backup.Codes[1], 1, total + 9));
        Assert.Equal(total + 9, session.Status.TotalChunks);

        // One against one: the total that was there first stays, and the code is kept for later.
        Assert.Equal(AddCodeResult.Conflict(2), session.AddCode(backup.Codes[2]));
        Assert.Equal(total + 9, session.Status.TotalChunks);

        Assert.Equal(AddCodeResult.Accepted(0), session.AddCode(backup.Codes[0]));
        Assert.Equal(total, session.Status.TotalChunks);
        Assert.Equal(1, session.Status.ReceivedChunks);

        RecoveryFixtures.AddAll(session, backup.Codes);
        AssemblyResult result = session.TryAssemble();
        Assert.True(result.HashVerified);
        Assert.Equal(content, result.Content);
    }

    [Fact]
    public async Task ReplaceHeld_AfterAWrongIndex_LetsTheRecoveryVerify()
    {
        byte[] content = RecoveryFixtures.Incompressible(3_000);
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync(content);
        RecoverySession session = new();
        session.AddCode(Renumber(backup.Codes[1], 2, backup.Codes.Count - 1));

        IReadOnlyList<AddCodeResult> results = RecoveryFixtures.AddAll(session, backup.Codes);
        Assert.Equal(AddCodeResult.Conflict(2), results[2]);
        Assert.Equal([2], session.Status.ConflictingIndexes);
        Assert.Equal(AssemblyOutcome.HashMismatch, session.TryAssemble().Outcome);
        Assert.Equal([2], session.Status.ConflictingIndexes);

        Assert.True(session.ReplaceHeld(2));

        Assert.Empty(session.Status.ConflictingIndexes);
        Assert.Equal(content, session.TryAssemble().Content);
        Assert.True(session.TryAssemble().HashVerified);
    }

    [Fact]
    public async Task ReplaceHeld_ForTheMetadataBlock_AdoptsTheOtherOne()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();
        session.AddCode(RecoveryFixtures.Code(
            backup.BackupId,
            HardCopyFormat.MetadataIndex,
            backup.Codes.Count - 1,
            Encoding.UTF8.GetBytes(BackupMetadataCodec.Format(backup.Metadata with { FileName = "other.bin" }))));
        session.AddCode(backup.Codes[0]);

        Assert.True(session.ReplaceHeld(HardCopyFormat.MetadataIndex));

        Assert.Equal(RecoveryFixtures.FileName, session.Status.Metadata?.FileName);
    }

    [Fact]
    public async Task KeepHeld_ForgetsTheNewcomer()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();
        RecoveryFixtures.AddAll(session, backup.Codes);
        session.AddCode(RecoveryFixtures.Code(backup.BackupId, 1, backup.Codes.Count - 1, [9, 9, 9]));

        Assert.True(session.KeepHeld(1));

        Assert.Empty(session.Status.ConflictingIndexes);
        Assert.True(session.TryAssemble().HashVerified);
    }

    [Fact]
    public async Task ReplaceHeldAndKeepHeld_WithoutAConflict_ChangeNothing()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();
        Assert.False(session.ReplaceHeld(1));
        Assert.False(session.KeepHeld(1));

        session.AddCode(backup.Codes[1]);

        Assert.False(session.ReplaceHeld(1));
        Assert.False(session.KeepHeld(1));
        Assert.Equal(1, session.Status.ReceivedChunks);
    }

    [Fact]
    public async Task TryAssemble_Verified_SettlesWhatWasStillOpen()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();
        RecoveryFixtures.AddAll(session, backup.Codes);
        session.AddCode(RecoveryFixtures.Code(backup.BackupId, 1, backup.Codes.Count - 1, [9, 9, 9]));

        Assert.True(session.TryAssemble().HashVerified);

        Assert.Empty(session.Status.ConflictingIndexes);
    }

    /// <summary>The same code with another number in its header, as a slip of the finger leaves it.</summary>
    private static string Renumber(string code, int index, int total)
    {
        Assert.True(HeaderCodec.TryParseCode(code, out CodeHeader header, out string? payload));

        return HeaderCodec.FormatCode(new CodeHeader(header.BackupId, index, total, header.Crc), payload);
    }
}
