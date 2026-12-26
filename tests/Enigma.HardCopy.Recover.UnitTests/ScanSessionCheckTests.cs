using System;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Recover.Resources;
using Enigma.HardCopy.Recover.ViewModels;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI;
using Xunit;

namespace Enigma.HardCopy.Recover.UnitTests;

/// <summary>
/// Checking a printed backup: the same scan, with a verdict at its end and never a file.
/// </summary>
public sealed class ScanSessionCheckTests : ScanSessionTestBase
{
    [Fact]
    public async Task StartCheck_TurnsTheCameraOn_ForACheck()
    {
        ScanSessionViewModel session = CreateSession();

        await session.StartCheckCommand.ExecuteAsync(null);

        Assert.Equal(ScanState.Scanning, session.State);
        Assert.True(_scanner.IsRunning);
        Assert.Equal(SessionPurpose.Check, session.Purpose);
        Assert.True(session.IsChecking);
        Assert.Equal(Strings.CheckProgressHeader, session.ProgressTitle);
        Assert.False(session.CanStartCheck);
    }

    // The whole point of a check: the same scan, then a verdict on the hash — and never a file.
    [Fact]
    public async Task ACompleteCheck_VerifiesTheHash_AndSavesNothing()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(1_200));
        ScanSessionViewModel session = await ScanningSessionAsync(SessionPurpose.Check);

        _scanner.Show([.. Shuffled(backup.Codes)]);
        await VerificationAsync(session);

        Assert.Equal(ScanState.Complete, session.State);
        Assert.False(_scanner.IsRunning);
        Assert.Equal(StatusMessage.Success(Strings.CheckPassed), session.CheckVerdict);
        Assert.Equal(session.CheckVerdict, Assert.Single(_notifications.Published));
        Assert.Empty(_saver.SuggestedNames);
        Assert.Null(_saver.Destination!.Written);
        Assert.False(session.CanSave);
        Assert.False(session.SaveCommand.CanExecute(null));
        Assert.False(session.Progress.HasUnverified);
        Assert.False(session.IsBusy);
    }

    [Fact]
    public async Task ACheck_OnAHashMismatch_FailsNamingBothHashes_AndOffersNothingToSave()
    {
        (ScanSessionViewModel session, EncodedBackup backup) = await MismatchedSessionAsync(SessionPurpose.Check);

        await VerificationAsync(session);

        StatusMessage? verdict = session.CheckVerdict;
        Assert.NotNull(verdict);
        Assert.True(verdict.IsError);
        Assert.Contains(backup.Metadata.Sha256Hex, verdict.Text, StringComparison.Ordinal);
        Assert.Contains(WrongHash, verdict.Text, StringComparison.Ordinal);
        Assert.Equal(verdict, Assert.Single(_notifications.Published));
        Assert.False(session.CanSave);
        Assert.False(session.Progress.HasUnverified);
        Assert.False(session.SaveAnywayCommand.CanExecute(null));
        Assert.Empty(_saver.SuggestedNames);
        Assert.Empty(_confirmations.UnverifiedSaveAsks);
    }

    [Fact]
    public async Task ACheckOfAnEmptyFilesBackup_PassesWithTheMetadataCodeAlone()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync([]);
        ScanSessionViewModel session = await ScanningSessionAsync(SessionPurpose.Check);

        _scanner.Show(backup.Codes[0]);
        await VerificationAsync(session);

        Assert.Equal(StatusMessage.Success(Strings.CheckPassed), session.CheckVerdict);
        Assert.Empty(_saver.SuggestedNames);
    }

    [Fact]
    public async Task StartCheck_IsOnlyOfferedWhileTheSessionIsEmpty()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(600));
        ScanSessionViewModel session = await ScanningSessionAsync();
        Assert.False(session.CanStartCheck);

        _scanner.Show(backup.Codes[1]);
        session.StopScanningCommand.Execute(null);

        Assert.False(session.CanStartCheck);
        Assert.False(session.StartCheckCommand.CanExecute(null));
        Assert.True(session.StartScanningCommand.CanExecute(null));
    }

    [Fact]
    public async Task ResumingAPausedCheck_CarriesOnChecking()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(1_200));
        ScanSessionViewModel session = await ScanningSessionAsync(SessionPurpose.Check);
        _scanner.Show(backup.Codes[1]);
        session.StopScanningCommand.Execute(null);
        Assert.Equal(Strings.ResumeScanning, session.StartLabel);

        await session.StartScanningCommand.ExecuteAsync(null);
        _scanner.Show([.. backup.Codes]);
        await VerificationAsync(session);

        Assert.Equal(SessionPurpose.Check, session.Purpose);
        Assert.Equal(StatusMessage.Success(Strings.CheckPassed), session.CheckVerdict);
        Assert.Empty(_saver.SuggestedNames);
    }

    // Until a code is in, nothing has been committed to: the user may still change their mind.
    [Fact]
    public async Task StartScanning_AfterACheckThatReadNothing_MakesTheSessionARecovery()
    {
        ScanSessionViewModel session = await ScanningSessionAsync(SessionPurpose.Check);
        session.StopScanningCommand.Execute(null);
        Assert.True(session.CanStartCheck);

        await session.StartScanningCommand.ExecuteAsync(null);

        Assert.Equal(SessionPurpose.Recover, session.Purpose);
        Assert.Equal(Strings.ProgressHeader, session.ProgressTitle);
    }

    [Fact]
    public async Task NewSession_AfterACheck_ForgetsTheVerdict_AndChecksAgain()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(600));
        ScanSessionViewModel session = await ScanningSessionAsync(SessionPurpose.Check);
        _scanner.Show([.. backup.Codes]);
        await VerificationAsync(session);
        _confirmations.AgreeToDiscard = true;

        await session.NewSessionCommand.ExecuteAsync(null);

        Assert.Equal(1, _confirmations.DiscardAsks);
        Assert.False(session.HasCheckVerdict);
        Assert.False(session.Progress.HasAnyCode);
        Assert.Equal(SessionPurpose.Check, session.Purpose);
        Assert.Equal(ScanState.Scanning, session.State);
    }
}
