using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.UnitTests.TestDoubles;
using Enigma.HardCopy.Desktop.ViewModels;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI;
using Enigma.HardCopy.UI.Resources;
using Enigma.HardCopy.UI.Services;
using Xunit;
using static Enigma.HardCopy.Desktop.UnitTests.RecoverViewModelFixtures;

namespace Enigma.HardCopy.Desktop.UnitTests;

/// <summary>
/// Rebuilding and saving the file on the recovery page, and the offer to save one that did not verify.
/// </summary>
public sealed class RecoverViewModelAssemblyTests
{
    [Fact]
    public async Task Assemble_WhenTheHashMatches_SavesTheOriginalBytes()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(1400);
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        (RecoverViewModel viewModel, FakeFileDialogService dialogs) = Create();
        FakeSaveTarget target = new(BackupFixtures.FileName);
        dialogs.RecoveredDestination = target;

        AddCodes(viewModel, backup.Codes);
        await viewModel.AssembleCommand.ExecuteAsync(null);

        Assert.Equal(BackupFixtures.FileName, dialogs.SuggestedRecoveredName);
        Assert.Equal(content, target.Written);
        Assert.NotNull(viewModel.Message);
        Assert.Equal(MessageSeverity.Success, viewModel.Message.Severity);
        Assert.False(viewModel.Progress.HasUnverified);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task Assemble_WhenTheSaveDialogIsDismissed_StillReportsTheRecoveryVerified()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(600);
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        (RecoverViewModel viewModel, FakeFileDialogService dialogs) = Create();
        dialogs.RecoveredDestination = null;

        AddCodes(viewModel, backup.Codes);
        await viewModel.AssembleCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.Message);
        Assert.Equal(Strings.AssemblyVerified, viewModel.Message.Text);
        Assert.Equal(MessageSeverity.Success, viewModel.Message.Severity);
    }

    [Fact]
    public async Task Assemble_WhenTheHashDoesNotMatch_SavesNothing_AndOffersTheEscapeHatch()
    {
        MismatchedRecovery recovery = await CreateWithMismatchedHashAsync();
        FakeSaveTarget target = new(BackupFixtures.FileName);
        recovery.Dialogs.RecoveredDestination = target;

        await recovery.ViewModel.AssembleCommand.ExecuteAsync(null);

        Assert.Null(target.Written);
        Assert.Equal(0, recovery.Dialogs.RecoveredDestinationCalls);
        Assert.True(recovery.ViewModel.Progress.HasUnverified);
        Assert.True(recovery.ViewModel.SaveAnywayCommand.CanExecute(null));
        StatusMessage? message = recovery.ViewModel.Message;
        Assert.NotNull(message);
        Assert.Equal(MessageSeverity.Warning, message.Severity);

        // Both hashes: the one recorded in the backup, and the one the rebuilt bytes actually have.
        Assert.Contains(recovery.Tampered.Sha256Hex, message.Text, StringComparison.Ordinal);
        Assert.Contains(recovery.Backup.Metadata.Sha256Hex, message.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SaveAnyway_WritesTheUnverifiedBytes_AndClosesTheEscapeHatch()
    {
        MismatchedRecovery recovery = await CreateWithMismatchedHashAsync();
        FakeSaveTarget target = new(BackupFixtures.FileName);
        recovery.Dialogs.RecoveredDestination = target;

        await recovery.ViewModel.AssembleCommand.ExecuteAsync(null);
        await recovery.ViewModel.SaveAnywayCommand.ExecuteAsync(null);

        Assert.Equal(recovery.Content, target.Written);
        StatusMessage? message = recovery.ViewModel.Message;
        Assert.NotNull(message);
        Assert.Equal(MessageSeverity.Warning, message.Severity);
        Assert.False(recovery.ViewModel.Progress.HasUnverified);
    }

    [Fact]
    public async Task AnyNewCode_InvalidatesTheUnverifiedResult()
    {
        MismatchedRecovery recovery = await CreateWithMismatchedHashAsync();

        await recovery.ViewModel.AssembleCommand.ExecuteAsync(null);
        Assert.True(recovery.ViewModel.Progress.HasUnverified);

        AddCodes(recovery.ViewModel, [recovery.Backup.Codes[1]]);

        Assert.False(recovery.ViewModel.Progress.HasUnverified);
        Assert.False(recovery.ViewModel.SaveAnywayCommand.CanExecute(null));
    }

    [Fact]
    public async Task Assemble_WhenTheBackupIsMarkedEncrypted_RefusesIt()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(600);
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        (RecoverViewModel viewModel, FakeFileDialogService dialogs) = Create();
        FakeSaveTarget target = new(BackupFixtures.FileName);
        dialogs.RecoveredDestination = target;

        AddCodes(viewModel, [.. backup.Codes.Skip(1)]);
        AddCodes(viewModel, [BackupFixtures.MetadataCodeWith(backup, backup.Metadata with { IsEncrypted = true })]);
        await viewModel.AssembleCommand.ExecuteAsync(null);

        Assert.Null(target.Written);
        Assert.False(viewModel.Progress.HasUnverified);
        Assert.NotNull(viewModel.Message);
        Assert.Equal(Strings.AssemblyEncryptionUnsupported, viewModel.Message.Text);
        Assert.Equal(MessageSeverity.Error, viewModel.Message.Severity);
    }

    [Fact]
    public async Task Assemble_WhenTheWriteFails_ReportsIt()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(600);
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        (RecoverViewModel viewModel, FakeFileDialogService dialogs) = Create();
        dialogs.RecoveredDestination = new FakeSaveTarget(
            BackupFixtures.FileName,
            new IOException("no space left on device"));

        AddCodes(viewModel, backup.Codes);
        await viewModel.AssembleCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.Message);
        Assert.Equal(MessageSeverity.Error, viewModel.Message.Severity);
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, Strings.RecoverWriteFailedFormat, UiStrings.FailureUnknown),
            viewModel.Message.Text);
        Assert.False(viewModel.IsBusy);
    }
}
