using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Enigma.HardCopy.TestSupport;
using Xunit;
using static Enigma.HardCopy.Core.UnitTests.RecoverySessionFixtures;

namespace Enigma.HardCopy.Core.UnitTests;

/// <summary>
/// The recovery state machine: what a session does with each code or image it is offered, and what it reports while codes
/// are still missing.
/// </summary>
public sealed class RecoverySessionTests
{
    [Fact]
    public void Status_BeforeAnyCode_KnowsNothingAndClaimsNothingIsMissing()
    {
        RecoveryStatus status = new RecoverySession().Status;

        Assert.Null(status.BackupId);
        Assert.Null(status.Metadata);
        Assert.Null(status.TotalChunks);
        Assert.False(status.HasMetadata);
        Assert.False(status.IsComplete);
        Assert.Equal(0, status.ReceivedChunks);
        Assert.Empty(status.MissingIndexes);
    }

    [Fact]
    public async Task AddCode_TheMetadataBlock_IsAcceptedAndReadInFull()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();

        AddCodeResult result = session.AddCode(backup.Codes[0]);

        Assert.Equal(AddCodeResult.Accepted(HardCopyFormat.MetadataIndex), result);
        RecoveryStatus status = session.Status;
        Assert.True(status.HasMetadata);

        // Field for field — BackupMetadata is a record, so this compares the name, size, hash, both flags,
        // the chunk size and the date at once. Anything the codec dropped would show up here.
        Assert.Equal(backup.Metadata, status.Metadata);
        Assert.Equal(backup.BackupId, status.BackupId);
        Assert.Equal(backup.Codes.Count - 1, status.TotalChunks);
        Assert.False(status.IsComplete);
    }

    // The chunk count lives in every header, so it is known from the first code accepted — the UI can show
    // "1 of 7" before it knows what the file is even called.
    [Fact]
    public async Task AddCode_ADataChunk_FixesTheBackupIdAndTotalBeforeTheMetadataBlockArrives()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();

        AddCodeResult result = session.AddCode(backup.Codes[3]);

        Assert.Equal(AddCodeResult.Accepted(3), result);
        RecoveryStatus status = session.Status;
        Assert.Equal(backup.BackupId, status.BackupId);
        Assert.Equal(backup.Codes.Count - 1, status.TotalChunks);
        Assert.Null(status.Metadata);
        Assert.False(status.HasMetadata);
        Assert.False(status.IsComplete);
        Assert.Equal(1, status.ReceivedChunks);
        Assert.DoesNotContain(3, status.MissingIndexes);
    }

    [Fact]
    public async Task Status_MissingIndexes_AreTheOnesNotYetInAscendingOrder()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();
        int total = backup.Codes.Count - 1;

        session.AddCode(backup.Codes[0]);
        session.AddCode(backup.Codes[4]);
        session.AddCode(backup.Codes[1]);

        RecoveryStatus status = session.Status;
        Assert.Equal(2, status.ReceivedChunks);
        Assert.Equal(Enumerable.Range(2, total - 1).Where(index => index != 4), status.MissingIndexes);
        Assert.Equal(total - 2, status.MissingCount);
        Assert.False(status.IsComplete);
    }

    // One code decides what the session believes the total is, so a snapshot must not cost what that code claims.
    [Fact]
    public void Status_WithTheLargestTotalACodeMayClaim_CountsEverythingAndListsOnlyTheFirst()
    {
        RecoverySession session = new();

        AddCodeResult result = session.AddCode(
            RecoveryFixtures.Code(RecoveryFixtures.ForeignBackupId, 2, HardCopyFormat.MaxChunkCount, [1, 2, 3]));

        Assert.True(result.IsAccepted);
        RecoveryStatus status = session.Status;
        Assert.Equal(HardCopyFormat.MaxChunkCount - 1, status.MissingCount);
        Assert.Equal(RecoveryStatus.MaxListedMissingIndexes, status.MissingIndexes.Count);
        Assert.Equal([1, 3, 4], status.MissingIndexes.Take(3));
    }

    [Fact]
    public void AddCode_WithAnAbsurdTotal_IsMalformedAndLeavesTheSessionOpen()
    {
        RecoverySession session = new();
        string code = RecoveryFixtures.Code(RecoveryFixtures.ForeignBackupId, 1, 1, [1, 2, 3])
            .Replace(":1/1:", ":1/2000000000:", StringComparison.Ordinal);

        Assert.Equal(AddCodeResult.Malformed(), session.AddCode(code));

        Assert.Null(session.Status.BackupId);
        Assert.Equal(0, session.Status.MissingCount);
    }

    [Fact]
    public async Task AddCode_EveryCodeShuffled_LeavesTheSessionComplete()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();

        IReadOnlyList<AddCodeResult> results = RecoveryFixtures.AddAll(
            session,
            RecoveryFixtures.Shuffled(backup.Codes));

        Assert.All(
            results,
            result => Assert.True(result.IsAccepted, $"code {result.Index} was {result.Outcome}"),
            throwIfEmpty: true);
        RecoveryStatus status = session.Status;
        Assert.True(status.IsComplete);
        Assert.Empty(status.MissingIndexes);
        Assert.Equal(backup.Codes.Count - 1, status.ReceivedChunks);
    }

    [Fact]
    public async Task AddCode_AForeignBackupId_IsRejectedAndTheForeignIdIsReported()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();
        session.AddCode(backup.Codes[0]);

        AddCodeResult result = session.AddCode(
            RecoveryFixtures.Code(RecoveryFixtures.ForeignBackupId, 1, backup.Codes.Count - 1, [1, 2, 3]));

        Assert.Equal(AddCodeOutcome.WrongBackup, result.Outcome);
        Assert.Equal(1, result.Index);
        Assert.Equal(RecoveryFixtures.ForeignBackupId, result.BackupId);
        Assert.False(result.IsHeld);
        Assert.Equal(0, session.Status.ReceivedChunks);
        Assert.Equal(backup.BackupId, session.Status.BackupId);
    }

    // "Wrong backup" is relative to the session, not absolute: an empty session is recovering whichever
    // backup the first sound code belongs to.
    [Fact]
    public void AddCode_AnyBackupIdOnTheFirstCode_IsAccepted()
    {
        RecoverySession session = new();

        AddCodeResult result = session.AddCode(
            RecoveryFixtures.Code(RecoveryFixtures.ForeignBackupId, 1, 1, [1, 2, 3]));

        Assert.Equal(AddCodeResult.Accepted(1), result);
        Assert.Equal(RecoveryFixtures.ForeignBackupId, session.Status.BackupId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("hello")]
    [InlineData("EHC2:K7QA:1/2:00000000:AAAA")]
    [InlineData("XYZ1:K7QA:1/2:00000000:AAAA")]
    [InlineData("EHC1:K7QA:1/2:00000000")]
    [InlineData("EHC1:K7QA:1/2:00000000:")]
    [InlineData("EHC1:K7QA:X/2:00000000:AAAA")]
    [InlineData("EHC1:K7QA:3/2:00000000:AAAA")]
    [InlineData("EHC1:K7Q:1/2:00000000:AAAA")]
    [InlineData("EHC1:K7QA:1/2:1A2B3C:AAAA")]
    [InlineData("EHC1:K7QA:1/2:00000000:AA1A")]
    public void AddCode_NotACodeOfThisFormat_IsMalformedWithNoIndexToReport(string? code)
    {
        AddCodeResult result = new RecoverySession().AddCode(code);

        Assert.Equal(AddCodeResult.Malformed(), result);
        Assert.Null(result.Index);
        Assert.False(result.IsHeld);
    }

    [Fact]
    public async Task AddCode_ACodeCutShortOfItsPayload_IsMalformed()
    {
        EncodedBackup backup = await BackupAsync();

        Assert.Equal(
            AddCodeOutcome.Malformed,
            new RecoverySession().AddCode(RecoveryFixtures.Truncate(backup.Codes[1], 10)).Outcome);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    public async Task AddCode_ACharacterAlteredMidPayload_IsBadCrcAtThatIndex(int index)
    {
        EncodedBackup backup = await BackupAsync();

        AddCodeResult result = new RecoverySession().AddCode(
            RecoveryFixtures.FlipPayloadCharacter(backup.Codes[index]));

        Assert.Equal(AddCodeResult.BadCrc(index), result);
    }

    // The final character is the one the Base32 codec's padding rules cover, so the damage may be caught by
    // the codec rather than by the checksum. Either way it is the same thing to report: that code did not
    // survive, re-scan it.
    [Fact]
    public async Task AddCode_TheFinalCharacterAltered_IsBadCrc()
    {
        EncodedBackup backup = await BackupAsync();

        AddCodeResult result = new RecoverySession().AddCode(
            RecoveryFixtures.FlipLastPayloadCharacter(backup.Codes[2]));

        Assert.Equal(AddCodeResult.BadCrc(2), result);
    }

    [Fact]
    public async Task AddCode_APayloadCutInHalf_IsBadCrc()
    {
        EncodedBackup backup = await BackupAsync();

        AddCodeResult result = new RecoverySession().AddCode(
            RecoveryFixtures.TruncatePayload(backup.Codes[2]));

        Assert.Equal(AddCodeResult.BadCrc(2), result);
    }

    // A damaged code must not get to say what the session is recovering: its header is unverified, so a
    // misread backup ID would lock the session onto a backup that does not exist and reject every good code
    // that followed.
    [Fact]
    public async Task AddCode_ADamagedCode_DoesNotFixTheSessionIdentity()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();

        session.AddCode(RecoveryFixtures.FlipPayloadCharacter(backup.Codes[1]));

        RecoveryStatus status = session.Status;
        Assert.Null(status.BackupId);
        Assert.Null(status.TotalChunks);
        Assert.Equal(0, status.ReceivedChunks);

        // Still open to any backup, which is what proves nothing was locked in.
        Assert.True(session.AddCode(RecoveryFixtures.Code(RecoveryFixtures.ForeignBackupId, 1, 1, [7])).IsAccepted);
    }

    [Fact]
    public async Task AddCode_TypedByHandInLowerCaseAcrossSeveralLines_IsAccepted()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();

        IReadOnlyList<AddCodeResult> results = RecoveryFixtures.AddAll(
            session,
            backup.Codes.Select(AsTypedByHand));

        Assert.All(results, result => Assert.True(result.IsAccepted), throwIfEmpty: true);
        Assert.True(session.TryAssemble().HashVerified);
    }

    [Fact]
    public void AddCode_IntactBytesThatAreNotAMetadataBlock_IsMalformed()
    {
        string code = RecoveryFixtures.Code(
            FixedBackupIdGenerator.DefaultBackupId,
            HardCopyFormat.MetadataIndex,
            2,
            Encoding.UTF8.GetBytes("this is not a metadata block"));
        RecoverySession session = new();

        AddCodeResult result = session.AddCode(code);

        Assert.Equal(AddCodeResult.Malformed(HardCopyFormat.MetadataIndex), result);
        Assert.Null(session.Status.Metadata);
        Assert.Null(session.Status.BackupId);
    }

    [Fact]
    public void AddCode_MetadataBytesThatAreNotValidUtf8_IsMalformed()
    {
        string code = RecoveryFixtures.Code(
            FixedBackupIdGenerator.DefaultBackupId,
            HardCopyFormat.MetadataIndex,
            2,
            [0xFF, 0xFE, 0x41]);

        AddCodeResult result = new RecoverySession().AddCode(code);

        Assert.Equal(AddCodeResult.Malformed(HardCopyFormat.MetadataIndex), result);
    }

    [Fact]
    public void AddImage_NullStream_Throws()
        => Assert.Throws<ArgumentNullException>(() => new RecoverySession().AddImage(null!));

    [Fact]
    public void AddImage_BytesThatAreNotAnImage_ReportsTheFileRatherThanTheCodes()
    {
        ImageScanResult result = RecoveryFixtures.AddImage(new RecoverySession(), RecoveryFixtures.NotAnImage());

        Assert.False(result.IsImageReadable);
        Assert.Empty(result.Results);
        Assert.Equal(0, result.CodesFound);
        Assert.Equal(0, result.AcceptedCount);
    }

    // The session is documented as safe to hand to background work, which is exactly what PHASE05's
    // multi-image import will do. Every code goes in four times from several threads at once: each must end
    // up held exactly once, and the file must still verify.
    [Fact]
    public async Task AddCode_FromSeveralThreadsAtOnce_KeepsTheSessionConsistent()
    {
        EncodedBackup backup = await BackupAsync();
        RecoverySession session = new();
        string[] offered =
            [.. Enumerable.Range(0, 4).SelectMany(seed => RecoveryFixtures.Shuffled(backup.Codes, seed))];

        AddCodeResult[] results = new AddCodeResult[offered.Length];
        Parallel.For(0, offered.Length, index => results[index] = session.AddCode(offered[index]));

        Assert.All(
            results,
            result => Assert.True(result.IsHeld, $"code {result.Index} was {result.Outcome}"),
            throwIfEmpty: true);
        Assert.Equal(backup.Codes.Count, results.Count(result => result.IsAccepted));
        RecoveryStatus status = session.Status;
        Assert.True(status.IsComplete);
        Assert.Equal(backup.Codes.Count - 1, status.ReceivedChunks);
        Assert.True(session.TryAssemble().HashVerified);
    }

    /// <summary>
    /// The same code as someone would type it off the page: lower case, broken across lines, with stray
    /// spaces. Every field of the format is upper-case or numeric and none contains whitespace, so none of
    /// this can lose information.
    /// </summary>
    private static string AsTypedByHand(string code)
    {
        StringBuilder typed = new("  ");
        for (int index = 0; index < code.Length; index += 40)
        {
            typed.Append(code.AsSpan(index, Math.Min(40, code.Length - index))).Append('\n');
        }

        return typed.ToString().ToLowerInvariant();
    }
}
