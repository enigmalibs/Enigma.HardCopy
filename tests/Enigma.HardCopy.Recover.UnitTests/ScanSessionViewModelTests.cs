using System;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Recover.Resources;
using Enigma.HardCopy.Recover.Services;
using Enigma.HardCopy.Recover.ViewModels;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI;
using Enigma.HardCopy.UI.Resources;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.HardCopy.Recover.UnitTests;

/// <summary>
/// The scan session from the introduction to the last code: the camera, the codes it reads, and starting over.
/// </summary>
public sealed class ScanSessionViewModelTests : ScanSessionTestBase
{
    [Fact]
    public void Initially_NothingIsRead_AndTheCameraIsOff()
    {
        ScanSessionViewModel session = CreateSession();

        Assert.Equal(ScanState.Ready, session.State);
        Assert.False(session.Progress.HasAnyCode);
        Assert.True(session.ShowIntroduction);
        Assert.Equal(Strings.StartScanning, session.StartLabel);
        Assert.Equal(Strings.CodesProgressUnknown, session.Progress.CodesText);
        Assert.Equal(0d, session.Progress.ProgressPercent);
        Assert.False(session.Progress.HasMissing);
        Assert.True(session.StartScanningCommand.CanExecute(null));
        Assert.False(session.SaveCommand.CanExecute(null));
        Assert.Equal(0, _scanner.StartCount);
        Assert.Equal(SessionPurpose.Recover, session.Purpose);
        Assert.Equal(Strings.ProgressHeader, session.ProgressTitle);
        Assert.True(session.CanStartCheck);
        Assert.True(session.StartCheckCommand.CanExecute(null));
        Assert.False(session.HasCheckVerdict);
    }

    [Fact]
    public async Task StartScanning_WhenTheCameraStarts_Scans()
    {
        ScanSessionViewModel session = CreateSession();

        await session.StartScanningCommand.ExecuteAsync(null);

        Assert.Equal(ScanState.Scanning, session.State);
        Assert.True(_scanner.IsRunning);
        Assert.False(session.HasCameraProblem);
        Assert.True(session.StopScanningCommand.CanExecute(null));
    }

    [Theory]
    [InlineData(CameraStartResult.PermissionDenied)]
    [InlineData(CameraStartResult.Unavailable)]
    public async Task StartScanning_WhenTheCameraDoesNotStart_ExplainsWhy_AndCanBeRetried(CameraStartResult result)
    {
        _scanner.NextStartResult = result;
        ScanSessionViewModel session = CreateSession();

        await session.StartScanningCommand.ExecuteAsync(null);

        Assert.Equal(ScanState.Ready, session.State);
        Assert.Equal(
            result is CameraStartResult.PermissionDenied ? Strings.CameraPermissionDenied : Strings.CameraUnavailable,
            session.CameraProblem);
        Assert.True(session.StartScanningCommand.CanExecute(null));

        _scanner.NextStartResult = CameraStartResult.Started;
        await session.StartScanningCommand.ExecuteAsync(null);

        Assert.Equal(ScanState.Scanning, session.State);
        Assert.False(session.HasCameraProblem);
    }

    // Nothing on the page works while the camera is starting, so a start that throws must never leave it there —
    // least of all with codes already read, which exist only in this session.
    [Fact]
    public async Task ResumingScanning_WhenTheCameraThrows_KeepsTheCodes_AndCanBeRetried()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(1_200));
        ScanSessionViewModel session = await ScanningSessionAsync();
        _scanner.Show(backup.Codes[0], backup.Codes[1]);
        session.StopScanningCommand.Execute(null);
        string received = session.Progress.CodesText;
        _scanner.StartFailure = new InvalidOperationException("the camera service died");

        await session.StartScanningCommand.ExecuteAsync(null);

        Assert.Equal(ScanState.Ready, session.State);
        Assert.Equal(Strings.CameraUnavailable, session.CameraProblem);
        Assert.Equal(received, session.Progress.CodesText);
        Assert.True(session.StartScanningCommand.CanExecute(null));

        _scanner.StartFailure = null;
        await session.StartScanningCommand.ExecuteAsync(null);
        _scanner.Show([.. backup.Codes]);

        Assert.False(session.HasCameraProblem);
        Assert.Equal(ScanState.Complete, session.State);
    }

    [Fact]
    public async Task StartScanning_WhenTheStartIsCalledOff_IsReadyAgain_WithNothingToExplain()
    {
        _scanner.Pending = new TaskCompletionSource<CameraStartResult>();
        ScanSessionViewModel session = CreateSession();

        Task start = session.StartScanningCommand.ExecuteAsync(null);
        Assert.Equal(ScanState.Starting, session.State);
        session.StartScanningCommand.Cancel();
        await start;

        Assert.Equal(ScanState.Ready, session.State);
        Assert.False(session.HasCameraProblem);
    }

    [Fact]
    public async Task CodesInAnyOrder_CompleteTheSession_AndTheCameraStopsByItself()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(1_200));
        ScanSessionViewModel session = await ScanningSessionAsync();

        foreach (string code in Shuffled(backup.Codes))
        {
            _scanner.Show(code);
        }

        Assert.Equal(ScanState.Complete, session.State);
        Assert.False(_scanner.IsRunning);
        Assert.Equal(1, _scanner.StopCount);
        Assert.Equal(backup.Codes.Count, _haptics.AcceptedCount);
        Assert.Equal(0, _haptics.RejectedCount);
        Assert.Equal(100d, session.Progress.ProgressPercent);
        Assert.False(session.Progress.HasMissing);
        Assert.True(session.CanSave);
        Assert.True(session.SaveCommand.CanExecute(null));
        Assert.False(session.VerifyCommand.CanExecute(null));
        Assert.False(session.HasCheckVerdict);
        Assert.Equal(StatusMessage.Success(Strings.SessionComplete), Assert.Single(_notifications.Published));
    }

    [Fact]
    public async Task Progress_CountsTheMetadataCodeAsOneMoreCode_AndListsWhatIsMissing()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(3_000));
        int total = backup.Codes.Count - 1;
        Assert.True(total >= 5, "the fixture needs a handful of data codes");
        ScanSessionViewModel session = await ScanningSessionAsync();

        _scanner.Show(backup.Codes[2]);

        Assert.True(session.Progress.HasAnyCode);
        Assert.False(session.ShowIntroduction);
        Assert.Equal(BackupFixtures.BackupId, session.Progress.BackupId);
        Assert.Equal(Format(Strings.CodesProgressFormat, 1, total), session.Progress.CodesText);
        Assert.Equal(Strings.MetadataMissing, session.MetadataText);
        Assert.Null(session.Progress.FileName);
        Assert.Equal(100d / (total + 1), session.Progress.ProgressPercent, precision: 6);
        Assert.True(session.Progress.HasMissing);
        Assert.Equal($"1, 3–{total}", session.Progress.MissingText);

        _scanner.Show(backup.Codes[0]);

        Assert.Equal(Strings.MetadataReceived, session.MetadataText);
        Assert.Equal(BackupFixtures.FileName, session.Progress.FileName);
        Assert.Equal(backup.Metadata.Sha256Hex, session.Progress.ExpectedSha256);
        Assert.Equal(Format(UiStrings.FileSizeFormat, backup.Metadata.OriginalSizeInBytes), session.Progress.FileSizeText);
        Assert.Equal(200d / (total + 1), session.Progress.ProgressPercent, precision: 6);
    }

    // The camera reports a code on every frame it is in view. Without the set of texts already handled, the haptics
    // would buzz continuously and the last-code line would never settle.
    [Fact]
    public async Task ACodeHeldInView_IsHandledOnce()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(600));
        ScanSessionViewModel session = await ScanningSessionAsync();

        _scanner.Show(backup.Codes[1]);
        StatusMessage? first = session.LastScan;
        _scanner.Show(backup.Codes[1]);
        _scanner.Show(backup.Codes[1], backup.Codes[1]);

        Assert.Equal(1, _haptics.AcceptedCount);
        Assert.Same(first, session.LastScan);
        Assert.Empty(_notifications.Published);
    }

    [Fact]
    public async Task ACodeFromAnotherBackup_IsRefusedOnce_WithAWarningNamingBothBackups()
    {
        EncodedBackup mine = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(600));
        EncodedBackup other = await BackupFixtures.EncodeAsync(
            BackupFixtures.IncompressibleBytes(600, seed: 2),
            backupId: BackupFixtures.OtherBackupId);
        ScanSessionViewModel session = await ScanningSessionAsync();
        _scanner.Show(mine.Codes[1]);
        string progressBefore = session.Progress.CodesText;

        _scanner.Show(other.Codes[2]);
        _scanner.Show(other.Codes[2]);

        StatusMessage warning = Assert.Single(_notifications.Published);
        Assert.True(warning.IsWarning);
        Assert.Contains(BackupFixtures.OtherBackupId, warning.Text, StringComparison.Ordinal);
        Assert.Contains(BackupFixtures.BackupId, warning.Text, StringComparison.Ordinal);
        Assert.Equal(warning, session.LastScan);
        Assert.Equal(1, _haptics.RejectedCount);
        Assert.Equal(progressBefore, session.Progress.CodesText);
        Assert.Equal(BackupFixtures.BackupId, session.Progress.BackupId);
    }

    [Fact]
    public async Task ADamagedCode_IsReportedAsAnError_AndChangesNothing()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(600));
        ScanSessionViewModel session = await ScanningSessionAsync();

        _scanner.Show(BackupFixtures.DamagePayload(backup.Codes[1]));

        StatusMessage error = Assert.Single(_notifications.Published);
        Assert.True(error.IsError);
        Assert.Equal(Format(Strings.CodeBadCrcFormat, 1), error.Text);
        Assert.Equal(1, _haptics.RejectedCount);
        Assert.False(session.Progress.HasAnyCode);
    }

    [Fact]
    public async Task AQrCodeThatIsNotOneOfOurs_IsReportedOnce()
    {
        ScanSessionViewModel session = await ScanningSessionAsync();

        _scanner.Show("https://example.invalid/menu");
        _scanner.Show("https://example.invalid/menu");

        Assert.Equal(StatusMessage.Error(Strings.CodeMalformed), Assert.Single(_notifications.Published));
        Assert.Equal(1, _haptics.RejectedCount);
        Assert.False(session.Progress.HasAnyCode);
    }

    // Within one run of the camera a code is held in view for many frames. After a pause it was held up on purpose.
    [Fact]
    public async Task AfterAPause_ARefusedCodeIsReportedAgain_AnAcceptedOneIsNot()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(600));
        ScanSessionViewModel session = await ScanningSessionAsync();
        _scanner.Show(backup.Codes[1], "https://example.invalid/menu");

        session.StopScanningCommand.Execute(null);
        await session.StartScanningCommand.ExecuteAsync(null);
        StatusMessage? beforeThePause = session.LastScan;
        _scanner.Show(backup.Codes[1]);
        Assert.Same(beforeThePause, session.LastScan);
        _scanner.Show(backup.Codes[1], "https://example.invalid/menu");
        _scanner.Show(backup.Codes[1], "https://example.invalid/menu");

        Assert.Equal(2, _haptics.RejectedCount);
        Assert.Equal(2, _notifications.Published.Count);
        Assert.Equal(1, _haptics.AcceptedCount);
        Assert.Equal(StatusMessage.Error(Strings.CodeMalformed), session.LastScan);
    }

    [Fact]
    public async Task CodesArrivingWhileTheCameraIsOff_AreIgnored()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(600));
        ScanSessionViewModel session = CreateSession();

        _scanner.Show(backup.Codes[1]);
        Assert.False(session.Progress.HasAnyCode);

        await session.StartScanningCommand.ExecuteAsync(null);
        session.StopScanningCommand.Execute(null);
        _scanner.Show(backup.Codes[1]);

        Assert.False(session.Progress.HasAnyCode);
        Assert.Equal(0, _haptics.AcceptedCount);
    }

    [Fact]
    public async Task StopScanning_PausesTheCamera_AndKeepsTheCodes()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(600));
        ScanSessionViewModel session = await ScanningSessionAsync();
        _scanner.Show(backup.Codes[1]);

        session.StopScanningCommand.Execute(null);

        Assert.Equal(ScanState.Ready, session.State);
        Assert.False(_scanner.IsRunning);
        Assert.True(session.Progress.HasAnyCode);
        Assert.Equal(Strings.ResumeScanning, session.StartLabel);
        Assert.False(session.ShowIntroduction);
    }

    [Fact]
    public async Task ACameraThatIsLost_IsExplained_KeepsTheCodes_AndCanBeStartedAgain()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(2_000));
        ScanSessionViewModel session = await ScanningSessionAsync();
        _scanner.Show(backup.Codes[1]);

        _scanner.Fail();
        Assert.Equal(ScanState.Ready, session.State);
        Assert.Equal(Strings.CameraLost, session.CameraProblem);
        Assert.True(session.Progress.HasAnyCode);
        Assert.True(session.StartScanningCommand.CanExecute(null));

        await session.StartScanningCommand.ExecuteAsync(null);
        Assert.Null(session.CameraProblem);
        _scanner.Show([.. backup.Codes]);
        Assert.Equal(ScanState.Complete, session.State);
    }

    // The user paused, or the last code came in, just before.
    [Fact]
    public async Task ACameraLostAfterTheScan_IsNoProblem()
    {
        ScanSessionViewModel session = await ScanningSessionAsync();
        session.StopScanningCommand.Execute(null);

        _scanner.Fail();

        Assert.Null(session.CameraProblem);
        Assert.Equal(ScanState.Ready, session.State);
    }

    [Fact]
    public async Task NewSession_WithNothingRead_DoesNotAsk_AndStartsTheCamera()
    {
        ScanSessionViewModel session = CreateSession();

        await session.NewSessionCommand.ExecuteAsync(null);

        Assert.Equal(0, _confirmations.DiscardAsks);
        Assert.Equal(ScanState.Scanning, session.State);
    }

    [Fact]
    public async Task NewSession_WhenDeclined_KeepsEverything()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(600));
        ScanSessionViewModel session = await ScanningSessionAsync();
        _scanner.Show(backup.Codes[1]);
        _confirmations.AgreeToDiscard = false;

        await session.NewSessionCommand.ExecuteAsync(null);

        Assert.Equal(1, _confirmations.DiscardAsks);
        Assert.True(session.Progress.HasAnyCode);
        Assert.Equal(ScanState.Scanning, session.State);
    }

    [Fact]
    public async Task NewSession_WhenConfirmed_ForgetsEverything_AndScansAgain()
    {
        EncodedBackup first = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(600));
        EncodedBackup second = await BackupFixtures.EncodeAsync(
            BackupFixtures.IncompressibleBytes(600, seed: 2),
            backupId: BackupFixtures.OtherBackupId);
        ScanSessionViewModel session = await ScanningSessionAsync();
        _scanner.Show(first.Codes[1]);
        _confirmations.AgreeToDiscard = true;

        await session.NewSessionCommand.ExecuteAsync(null);

        Assert.False(session.Progress.HasAnyCode);
        Assert.Null(session.LastScan);
        Assert.Equal(ScanState.Scanning, session.State);

        // The new session belongs to whichever backup is scanned first — and the old one's codes are new again.
        _scanner.Show(second.Codes[1]);
        Assert.Equal(BackupFixtures.OtherBackupId, session.Progress.BackupId);
        _scanner.Show(first.Codes[1]);
        Assert.True(_notifications.Published[^1].IsWarning);
    }

    // A backup of an empty file is the metadata code alone: there are no data codes to wait for.
    [Fact]
    public async Task AnEmptyFilesBackup_CompletesWithTheMetadataCodeAlone()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync([]);
        Assert.Single(backup.Codes);
        ScanSessionViewModel session = await ScanningSessionAsync();

        _scanner.Show(backup.Codes[0]);
        await session.SaveCommand.ExecuteAsync(null);

        Assert.Equal(ScanState.Complete, session.State);
        Assert.Equal(100d, session.Progress.ProgressPercent);
        Assert.Equal(Format(Strings.CodesProgressFormat, 0, 0), session.Progress.CodesText);
        Assert.Equal(Array.Empty<byte>(), _saver.Destination!.Written);
    }

    [Fact]
    public void Constructor_RejectsAMissingDependency()
        => Assert.Throws<ArgumentNullException>(() => new ScanSessionViewModel(
            null!,
            _haptics,
            Progress(),
            Writer(),
            new UserInteraction(_notifications, _confirmations),
            NullLogger<ScanSessionViewModel>.Instance));
}
