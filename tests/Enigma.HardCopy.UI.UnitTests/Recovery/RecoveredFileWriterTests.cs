using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Recovery;
using Enigma.HardCopy.UI.Resources;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.HardCopy.UI.UnitTests.Recovery;

/// <summary>
/// The save both applications share, down to the platform's file: what is asked, what is written and what is said.
/// </summary>
public sealed class RecoveredFileWriterTests
{
    private readonly Picker _picker = new();
    private readonly Question _question = new();
    private readonly RecordingLogger<RecoveredFileWriter> _logger = new();

    private int _writes;

    [Fact]
    public async Task AVerifiedFile_IsWrittenWithoutAQuestion()
    {
        RecoveredFileSave save = await SaveAsync(await RecoverAsync());

        Assert.Equal(new RecoveredFileSave(true, StatusMessage.Success("saved out.bin")), save);
        Assert.Equal(RecoveryFixtures.Content, _picker.File?.Content);
        Assert.Equal(RecoveryFixtures.FileName, _picker.SuggestedName);
        Assert.Equal(0, _question.Asked);
        Assert.Equal(1, _writes);
    }

    [Fact]
    public async Task AnUnverifiedFile_IsWrittenOnlyAfterAnAgreement_AndTheMessageSaysWhatItIs()
    {
        AssemblyResult result = await RecoverAsync(wrongHash: true);
        _question.Answer = true;

        RecoveredFileSave save = await SaveAsync(result);

        Assert.Equal(new RecoveredFileSave(true, StatusMessage.Warning("saved unverified out.bin")), save);
        Assert.Equal((result.Metadata?.Sha256Hex, result.Sha256Hex), _question.Hashes);
        Assert.Equal(RecoveryFixtures.Content, _picker.File?.Content);
    }

    // Asked before the picker, so that declining costs nothing.
    [Fact]
    public async Task ADeclinedQuestion_NeverReachesThePicker()
    {
        RecoveredFileSave save = await SaveAsync(await RecoverAsync(wrongHash: true));

        Assert.Same(RecoveredFileSave.Dismissed, save);
        Assert.Null(_picker.SuggestedName);
        Assert.Equal(0, _writes);
    }

    [Fact]
    public async Task ADismissedPicker_SaysNothing()
    {
        _picker.File = null;

        Assert.Same(RecoveredFileSave.Dismissed, await SaveAsync(await RecoverAsync()));
        Assert.Equal(0, _writes);
    }

    [Fact]
    public async Task AFailingPicker_IsReported()
    {
        _picker.Failure = new InvalidOperationException("no document provider");

        RecoveredFileSave save = await SaveAsync(await RecoverAsync());

        Assert.False(save.IsSaved);
        Assert.Equal(MessageSeverity.Error, save.Message?.Severity);
        Assert.Equal(LogLevel.Error, Assert.Single(_logger.Entries).Level);
    }

    [Fact]
    public async Task AFailingWrite_IsReported_AndLeavesNoFile()
    {
        FakeStorageFile file = new("out.bin") { WriteFailure = new IOException("disk full") };
        _picker.File = file;

        RecoveredFileSave save = await SaveAsync(await RecoverAsync());

        Assert.False(save.IsSaved);
        Assert.Equal(StatusMessage.Error($"failed: {UiStrings.FailureUnknown}"), save.Message);
        Assert.Null(file.Content);
        Assert.Equal(1, _writes);
    }

    [Fact]
    public async Task ANamelessBackup_IsOfferedTheDefaultName()
    {
        await SaveAsync(await RecoverAsync(name: "  "));

        Assert.Equal("default-name", _picker.SuggestedName);
    }

    [Fact]
    public async Task AResultWithoutAFile_IsRefused()
        => await Assert.ThrowsAsync<ArgumentException>(() => SaveAsync(AssemblyResult.Incomplete()));

    // Not a failed save: nothing is logged, and the page has nothing to say.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ACancelledSave_AsksNothing(bool wrongHash)
    {
        AssemblyResult result = await RecoverAsync(wrongHash);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => SaveAsync(result, new CancellationToken(canceled: true)));

        Assert.Equal(0, _question.Asked);
        Assert.Null(_picker.SuggestedName);
        Assert.Empty(_logger.Entries);
    }

    private Task<RecoveredFileSave> SaveAsync(AssemblyResult result, CancellationToken? cancellationToken = null)
    {
        RecoveredFileWriter writer = new(_picker, _question, RecoveryFixtures.Wording, _logger);

        return writer.SaveAsync(
            result,
            async write =>
            {
                _writes++;
                await write();
            },
            cancellationToken ?? TestContext.Current.CancellationToken);
    }

    private static async Task<AssemblyResult> RecoverAsync(bool wrongHash = false, string? name = null)
    {
        EncodedBackup backup = await RecoveryFixtures.EncodeAsync();
        BackupMetadata metadata = backup.Metadata with
        {
            FileName = name ?? backup.Metadata.FileName,
            Sha256Hex = wrongHash ? new string('0', 64) : backup.Metadata.Sha256Hex,
        };
        RecoverySession session = new();
        session.AddCode(BackupFixtures.MetadataCodeWith(backup, metadata));
        foreach (string code in backup.Codes.Skip(1))
        {
            session.AddCode(code);
        }

        return session.TryAssemble();
    }

    private sealed class Picker : IRecoveredFileSaver
    {
        internal FakeStorageFile? File { get; set; } = new("out.bin");

        internal Exception? Failure { get; set; }

        internal string? SuggestedName { get; private set; }

        public Task<ISaveTarget?> ChooseDestinationAsync(
            string suggestedFileName,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SuggestedName = suggestedFileName;

            return Failure is null
                ? Task.FromResult<ISaveTarget?>(File is null ? null : new StorageProviderSaveTarget(File.File, NullLogger<StorageProviderSaveTarget>.Instance))
                : Task.FromException<ISaveTarget?>(Failure);
        }
    }

    private sealed class Question : IConfirmationService
    {
        internal bool Answer { get; set; }

        internal int Asked { get; private set; }

        internal (string? Expected, string? Actual) Hashes { get; private set; }

        public Task<bool> ConfirmUnverifiedSaveAsync(
            string expectedSha256,
            string actualSha256,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Asked++;
            Hashes = (expectedSha256, actualSha256);

            return Task.FromResult(Answer);
        }

        public Task<bool> ConfirmDiscardAsync(CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("The writer discards nothing.");
    }
}
