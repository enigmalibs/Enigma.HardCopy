using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.Desktop.UnitTests.TestDoubles;
using Enigma.HardCopy.Desktop.ViewModels;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI;
using Enigma.HardCopy.UI.Recovery;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using static Enigma.HardCopy.Desktop.UnitTests.RecoverViewModelFixtures;

namespace Enigma.HardCopy.Desktop.UnitTests;

/// <summary>
/// The recovery page: codes typed or pasted, what is shown of them, and starting over.
/// </summary>
public sealed class RecoverViewModelTests
{
    [Fact]
    public void SplitCodes_OfNothing_FindsNothing()
    {
        Assert.Empty(RecoverViewModel.SplitCodes(null));
        Assert.Empty(RecoverViewModel.SplitCodes(string.Empty));
        Assert.Empty(RecoverViewModel.SplitCodes("   \r\n  "));
        Assert.Empty(RecoverViewModel.SplitCodes("just some prose with no code in it"));
    }

    [Fact]
    public void SplitCodes_OfOneCodeWrappedOverLines_FindsOneCode()
    {
        IReadOnlyList<string> codes = RecoverViewModel.SplitCodes("EHC1:ABCD:1/2:\nDEADBEEF:AAAA\nBBBB");

        Assert.Single(codes);
        Assert.StartsWith("EHC1:ABCD:1/2:", codes[0], StringComparison.Ordinal);
    }

    [Fact]
    public void SplitCodes_OfSeveralCodes_SplitsOnTheFormatsOwnPrefix()
    {
        IReadOnlyList<string> codes = RecoverViewModel.SplitCodes(
            "EHC1:ABCD:1/2:DEADBEEF:AAAA\nEHC1:ABCD:2/2:CAFEBABE:BBBB");

        Assert.Equal(2, codes.Count);
        Assert.Contains("1/2", codes[0], StringComparison.Ordinal);
        Assert.Contains("2/2", codes[1], StringComparison.Ordinal);
    }

    [Fact]
    public void SplitCodes_IsCaseInsensitive_BecauseTheSessionNormalizesAnyway()
        => Assert.Single(RecoverViewModel.SplitCodes("ehc1:abcd:1/2:deadbeef:aaaa"));

    [Fact]
    public void SplitCodes_IgnoresWhateverPrecedesTheFirstCode()
    {
        IReadOnlyList<string> codes = RecoverViewModel.SplitCodes("scanned from page 2:\nEHC1:ABCD:1/2:DEADBEEF:AAAA");

        Assert.Single(codes);
        Assert.StartsWith("EHC1", codes[0], StringComparison.Ordinal);
    }

    [Fact]
    public void ANewSession_KnowsNothing()
    {
        (RecoverViewModel viewModel, _) = Create();

        Assert.False(viewModel.Progress.HasAnyCode);
        Assert.False(viewModel.Progress.HasMetadata);
        Assert.False(viewModel.Progress.IsComplete);
        Assert.Null(viewModel.Progress.BackupId);
        Assert.Null(viewModel.Progress.FileName);
        Assert.Equal(Strings.RecoverChunksUnknown, viewModel.Progress.CodesText);
        Assert.Equal(Strings.RecoverMissingNothingKnown, viewModel.Progress.MissingText);
        Assert.Equal(0d, viewModel.Progress.ProgressPercent);
        Assert.False(viewModel.AssembleCommand.CanExecute(null));
        Assert.False(viewModel.AddCodesCommand.CanExecute(null));
        Assert.False(viewModel.Progress.HasUnverified);
        Assert.Empty(viewModel.Activity);
    }

    [Fact]
    public async Task AddCodes_TakesTheWholeBackup_AndReportsItComplete()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(1400);
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        (RecoverViewModel viewModel, _) = Create();

        AddCodes(viewModel, backup.Codes);

        Assert.True(viewModel.Progress.HasAnyCode);
        Assert.True(viewModel.Progress.HasMetadata);
        Assert.True(viewModel.Progress.IsComplete);
        Assert.Equal(BackupFixtures.BackupId, viewModel.Progress.BackupId);
        Assert.Equal(BackupFixtures.FileName, viewModel.Progress.FileName);
        Assert.Equal(backup.Metadata.Sha256Hex, viewModel.Progress.ExpectedSha256);
        Assert.Equal(Strings.RecoverMissingNone, viewModel.Progress.MissingText);
        Assert.Equal(100d, viewModel.Progress.ProgressPercent);
        Assert.True(viewModel.AssembleCommand.CanExecute(null));
        Assert.Null(viewModel.ManualEntry);
    }

    [Fact]
    public async Task AddCodes_OutOfOrder_TracksWhatIsStillMissing()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(1400);
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        (RecoverViewModel viewModel, _) = Create();

        // Last data code first, metadata block last — the order a pile of scanned sheets arrives in.
        AddCodes(viewModel, [backup.Codes[^1], backup.Codes[0]]);

        Assert.True(viewModel.Progress.HasMetadata);
        Assert.False(viewModel.Progress.IsComplete);
        Assert.False(viewModel.AssembleCommand.CanExecute(null));
        Assert.Contains("1", viewModel.Progress.MissingText, StringComparison.Ordinal);
        Assert.DoesNotContain(Strings.RecoverMissingNone, viewModel.Progress.MissingText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AddCodes_Twice_ReportsTheSecondAsADuplicate_AndChangesNothing()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(600);
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        (RecoverViewModel viewModel, _) = Create();

        AddCodes(viewModel, backup.Codes);
        string missingBefore = viewModel.Progress.MissingText;
        AddCodes(viewModel, [backup.Codes[1]]);

        Assert.Equal(MessageSeverity.Information, viewModel.Activity[0].Severity);
        Assert.Equal(missingBefore, viewModel.Progress.MissingText);
        Assert.True(viewModel.Progress.IsComplete);
    }

    [Fact]
    public async Task AddCodes_FromAnotherBackup_RejectsThemAndNamesTheForeignId()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(600);
        EncodedBackup mine = await BackupFixtures.EncodeAsync(content);
        EncodedBackup theirs = await BackupFixtures.EncodeAsync(content, backupId: "WXYZ");
        (RecoverViewModel viewModel, _) = Create();

        AddCodes(viewModel, [mine.Codes[0]]);
        AddCodes(viewModel, [theirs.Codes[1]]);

        Assert.Equal(MessageSeverity.Warning, viewModel.Activity[0].Severity);
        Assert.Contains("WXYZ", viewModel.Activity[0].Text, StringComparison.Ordinal);
        Assert.Equal(BackupFixtures.BackupId, viewModel.Progress.BackupId);
        Assert.Equal(0, ReceivedChunks(viewModel));
    }

    [Fact]
    public async Task AddCodes_WithADamagedPayload_ReportsTheIndexToRescan()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(600);
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        (RecoverViewModel viewModel, _) = Create();

        AddCodes(viewModel, [backup.Codes[0], BackupFixtures.DamagePayload(backup.Codes[1])]);

        Assert.Equal(MessageSeverity.Error, viewModel.Activity[0].Severity);
        Assert.Contains("1", viewModel.Activity[0].Text, StringComparison.Ordinal);
        Assert.Equal(0, ReceivedChunks(viewModel));
        Assert.False(viewModel.Progress.IsComplete);
    }

    [Fact]
    public void AddCodes_WithTextThatIsNoCode_SaysSoWithoutTouchingTheSession()
    {
        (RecoverViewModel viewModel, _) = Create();
        viewModel.ManualEntry = "the third line of the second page";

        Assert.True(viewModel.AddCodesCommand.CanExecute(null));
        viewModel.AddCodesCommand.Execute(null);

        Assert.NotNull(viewModel.Message);
        Assert.Equal(Strings.RecoverManualNoCodesFound, viewModel.Message.Text);
        Assert.Empty(viewModel.Activity);
        Assert.False(viewModel.Progress.HasAnyCode);
        Assert.Equal("the third line of the second page", viewModel.ManualEntry);
    }

    [Fact]
    public void AddCodes_WithNothingTyped_SaysThereIsNothingToAdd()
    {
        (RecoverViewModel viewModel, _) = Create();

        viewModel.AddCodesCommand.Execute(null);

        Assert.NotNull(viewModel.Message);
        Assert.Equal(Strings.RecoverManualEmpty, viewModel.Message.Text);
    }

    [Fact]
    public void AddCodes_WithSomethingThatOnlyLooksLikeACode_IsMalformed()
    {
        (RecoverViewModel viewModel, _) = Create();
        viewModel.ManualEntry = "EHC1:nonsense";

        viewModel.AddCodesCommand.Execute(null);

        Assert.Single(viewModel.Activity);
        Assert.Equal(MessageSeverity.Error, viewModel.Activity[0].Severity);
        Assert.Equal(Strings.CodeMalformed, viewModel.Activity[0].Text);
        Assert.False(viewModel.Progress.HasAnyCode);
    }

    [Fact]
    public async Task APaste_ChangesTheActivityListOnce_NewestFirst()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(1_500));
        (RecoverViewModel viewModel, _) = Create();
        int changes = 0;
        viewModel.Activity.CollectionChanged += (_, _) => changes++;
        viewModel.ManualEntry = string.Join('\n', [.. backup.Codes, "EHC1:nonsense"]);

        viewModel.AddCodesCommand.Execute(null);

        Assert.Equal(1, changes);
        Assert.Equal(backup.Codes.Count + 1, viewModel.Activity.Count);
        Assert.Equal(Strings.CodeMalformed, viewModel.Activity[0].Text);
    }

    [Fact]
    public async Task StartOver_ForgetsEverything()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(600);
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        (RecoverViewModel viewModel, _) = Create();

        AddCodes(viewModel, backup.Codes);
        Assert.True(viewModel.Progress.IsComplete);

        viewModel.StartOverCommand.Execute(null);

        Assert.False(viewModel.Progress.HasAnyCode);
        Assert.False(viewModel.Progress.HasMetadata);
        Assert.False(viewModel.Progress.IsComplete);
        Assert.Null(viewModel.Progress.BackupId);
        Assert.Null(viewModel.Message);
        Assert.Null(viewModel.ManualEntry);
        Assert.Empty(viewModel.Activity);
        Assert.Equal(Strings.RecoverMissingNothingKnown, viewModel.Progress.MissingText);
        Assert.False(viewModel.AssembleCommand.CanExecute(null));
    }

    // Without its metadata code the file cannot be rebuilt, so the bar must not read 100 %.
    [Fact]
    public async Task EveryDataCodeWithoutTheMetadataCode_IsNotAHundredPercent()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(600));
        (RecoverViewModel viewModel, _) = Create();

        AddCodes(viewModel, [.. backup.Codes.Skip(1)]);

        Assert.Equal(Strings.RecoverMissingNone, viewModel.Progress.MissingText);
        Assert.True(viewModel.Progress.ProgressPercent < 100d);
        Assert.False(viewModel.AssembleCommand.CanExecute(null));
    }

    [Fact]
    public void Constructor_RejectsMissingDependencies()
    {
        FakeFileDialogService dialogs = new();
        NullLogger<RecoverViewModel> logger = NullLogger<RecoverViewModel>.Instance;
        FakeConfirmationService confirmations = new();
        RecoveryProgress progress = Progress();
        RecoveredFileWriter writer = Writer(dialogs, confirmations);
        PageInteraction interaction = new(new FakeProgressOverlay(), new FakeNotificationService(), confirmations);

        Assert.Throws<ArgumentNullException>(() => new RecoverViewModel(null!, logger, progress, writer, interaction));
        Assert.Throws<ArgumentNullException>(() => new RecoverViewModel(dialogs, null!, progress, writer, interaction));
        Assert.Throws<ArgumentNullException>(() => new RecoverViewModel(dialogs, logger, null!, writer, interaction));
        Assert.Throws<ArgumentNullException>(() => new RecoverViewModel(dialogs, logger, progress, null!, interaction));
        Assert.Throws<ArgumentNullException>(() => new RecoverViewModel(dialogs, logger, progress, writer, null!));
    }
}
