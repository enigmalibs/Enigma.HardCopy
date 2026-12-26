using System;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Recover.Resources;
using Enigma.HardCopy.Recover.ViewModels;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI;
using Enigma.HardCopy.UI.Resources;
using Enigma.HardCopy.UI.Services;
using Xunit;

namespace Enigma.HardCopy.Recover.UnitTests;

/// <summary>
/// Saving what a scan session recovered, and the question before a file that did not verify.
/// </summary>
public sealed class ScanSessionSaveTests : ScanSessionTestBase
{
    [Fact]
    public async Task Save_WhenThePickerThrows_SaysSo_AndCanBeRetried()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(600);
        ScanSessionViewModel session = await CompleteSessionAsync(content);
        _notifications.Clear();
        _saver.Failure = new InvalidOperationException("no activity can open a document");

        await session.SaveCommand.ExecuteAsync(null);

        Assert.True(Assert.Single(_notifications.Published).IsError);
        Assert.False(session.IsBusy);
        Assert.True(session.SaveCommand.CanExecute(null));

        _saver.Failure = null;
        await session.SaveCommand.ExecuteAsync(null);

        Assert.Equal(content, _saver.Destination!.Written);
    }

    [Fact]
    public async Task Save_WhenTheFileVerifies_WritesTheExactBytes_UnderTheRecordedName()
    {
        byte[] original = BackupFixtures.IncompressibleBytes(1_000);
        ScanSessionViewModel session = await CompleteSessionAsync(original);

        await session.SaveCommand.ExecuteAsync(null);

        Assert.Equal(original, _saver.Destination!.Written);
        Assert.Equal([BackupFixtures.FileName], _saver.SuggestedNames);
        StatusMessage saved = _notifications.Published[^1];
        Assert.True(saved.IsSuccess);
        Assert.Equal(Format(Strings.SavedFormat, _saver.Destination.Name), saved.Text);
        Assert.False(session.Progress.HasUnverified);
    }

    [Fact]
    public async Task Save_WhenThePickerIsDismissed_WritesNothing_AndSaysNothing()
    {
        ScanSessionViewModel session = await CompleteSessionAsync(BackupFixtures.IncompressibleBytes(500));
        int published = _notifications.Published.Count;
        _saver.Destination = null;

        await session.SaveCommand.ExecuteAsync(null);

        Assert.Equal(published, _notifications.Published.Count);
        Assert.True(session.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task Save_WhenTheWriteFails_ReportsTheError()
    {
        ScanSessionViewModel session = await CompleteSessionAsync(BackupFixtures.IncompressibleBytes(500));
        _saver.Destination = new FakeSaveTarget(failure: new UnauthorizedAccessException("/storage/emulated/0/secret.key"));

        await session.SaveCommand.ExecuteAsync(null);

        StatusMessage failed = _notifications.Published[^1];
        Assert.True(failed.IsError);
        Assert.Equal(Format(Strings.SaveFailedFormat, UiStrings.FailureAccessDenied), failed.Text);
        Assert.False(session.IsBusy);
        Assert.True(session.SaveCommand.CanExecute(null));
    }

    [Fact]
    public async Task Save_OnAHashMismatch_WritesNothing_AndOffersSaveAnyway()
    {
        (ScanSessionViewModel session, EncodedBackup backup) = await MismatchedSessionAsync();

        await session.SaveCommand.ExecuteAsync(null);

        Assert.Null(_saver.Destination!.Written);
        Assert.Empty(_saver.SuggestedNames);
        StatusMessage warning = _notifications.Published[^1];
        Assert.True(warning.IsWarning);
        Assert.Contains(backup.Metadata.Sha256Hex, warning.Text, StringComparison.Ordinal);
        Assert.Contains(WrongHash, warning.Text, StringComparison.Ordinal);
        Assert.True(session.Progress.HasUnverified);
        Assert.True(session.SaveAnywayCommand.CanExecute(null));
    }

    [Fact]
    public async Task SaveAnyway_WhenDeclined_WritesNothing_AndKeepsTheOffer()
    {
        (ScanSessionViewModel session, _) = await MismatchedSessionAsync();
        await session.SaveCommand.ExecuteAsync(null);
        _confirmations.AgreeToUnverifiedSave = false;

        await session.SaveAnywayCommand.ExecuteAsync(null);

        Assert.Single(_confirmations.UnverifiedSaveAsks);
        Assert.Null(_saver.Destination!.Written);
        Assert.Empty(_saver.SuggestedNames);
        Assert.True(session.Progress.HasUnverified);
    }

    [Fact]
    public async Task SaveAnyway_WhenConfirmed_WritesTheBytes_NamesBothHashes_AndWithdrawsTheOffer()
    {
        (ScanSessionViewModel session, EncodedBackup backup) = await MismatchedSessionAsync();
        await session.SaveCommand.ExecuteAsync(null);
        _confirmations.AgreeToUnverifiedSave = true;

        await session.SaveAnywayCommand.ExecuteAsync(null);

        Assert.Equal((WrongHash, backup.Metadata.Sha256Hex), Assert.Single(_confirmations.UnverifiedSaveAsks));
        Assert.Equal(MismatchedContent, _saver.Destination!.Written);
        Assert.True(_notifications.Published[^1].IsWarning);
        Assert.False(session.Progress.HasUnverified);
    }
}
