using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Recover.Resources;
using Enigma.HardCopy.Recover.UnitTests.TestDoubles;
using Enigma.HardCopy.Recover.ViewModels;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Recovery;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.HardCopy.Recover.UnitTests;

/// <summary>
/// A scan session on doubles, driven the way a phone drives it: a camera that starts or does not, frames full of codes in
/// any order and repeated many times, a picker the user may back out of, and two questions they may refuse.
/// </summary>
public abstract class ScanSessionTestBase
{
    /// <summary>A hash no fixture's content has, recorded by the doctored metadata code.</summary>
    private protected const string WrongHash = "0000000000000000000000000000000000000000000000000000000000000000";

    private protected static readonly byte[] MismatchedContent = BackupFixtures.IncompressibleBytes(700, seed: 3);

    private protected readonly FakeCameraScanner _scanner = new();
    private protected readonly RecordingHapticFeedback _haptics = new();
    private protected readonly FakeRecoveredFileSaver _saver = new();
    private protected readonly FakeNotificationService _notifications = new();
    private protected readonly FakeConfirmationService _confirmations = new();

    private protected ScanSessionViewModel CreateSession() => new(
        _scanner,
        _haptics,
        Progress(),
        Writer(),
        new UserInteraction(_notifications, _confirmations),
        NullLogger<ScanSessionViewModel>.Instance);

    /// <summary>A recovery of its own, in this application's words.</summary>
    private protected static RecoveryProgress Progress()
        => new(RecoveryTexts.Wording, NullLogger<RecoveryProgress>.Instance);

    /// <summary>The shared writer, in this application's words, over the test's own doubles.</summary>
    private protected RecoveredFileWriter Writer()
        => new(_saver, _confirmations, RecoveryTexts.Wording, NullLogger<RecoveredFileWriter>.Instance);

    private protected async Task<ScanSessionViewModel> ScanningSessionAsync(SessionPurpose purpose = SessionPurpose.Recover)
    {
        ScanSessionViewModel session = CreateSession();
        await (purpose is SessionPurpose.Check ? session.StartCheckCommand : session.StartScanningCommand)
            .ExecuteAsync(null);

        return session;
    }

    /// <summary>Waits for the verification a check starts by itself when its last code arrives.</summary>
    private protected static async Task VerificationAsync(ScanSessionViewModel session)
    {
        Task? verification = session.VerifyCommand.ExecutionTask;
        Assert.NotNull(verification);

        await verification;
    }

    private protected async Task<ScanSessionViewModel> CompleteSessionAsync(byte[] content)
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        ScanSessionViewModel session = await ScanningSessionAsync();
        _scanner.Show([.. backup.Codes]);
        Assert.Equal(ScanState.Complete, session.State);

        return session;
    }

    /// <summary>
    /// A complete session whose metadata code records a hash the data codes do not have — the one way to reach a
    /// mismatch, since a correct encoder never produces one.
    /// </summary>
    private protected async Task<(ScanSessionViewModel Session, EncodedBackup Backup)> MismatchedSessionAsync(
        SessionPurpose purpose = SessionPurpose.Recover)
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(MismatchedContent);
        Assert.False(backup.Metadata.IsCompressed);
        string doctored = BackupFixtures.MetadataCodeWith(backup, backup.Metadata with { Sha256Hex = WrongHash });

        ScanSessionViewModel session = await ScanningSessionAsync(purpose);
        _scanner.Show([doctored, .. backup.Codes.Skip(1)]);
        Assert.Equal(ScanState.Complete, session.State);

        return (session, backup);
    }

    private protected static IReadOnlyList<string> Shuffled(IReadOnlyList<string> codes)
    {
        List<string> shuffled = [.. codes];
        Random random = new(79);
        for (int index = shuffled.Count - 1; index > 0; index--)
        {
            int swap = random.Next(index + 1);
            (shuffled[index], shuffled[swap]) = (shuffled[swap], shuffled[index]);
        }

        return shuffled;
    }

    private protected static string Format(string format, params object?[] arguments)
        => string.Format(CultureInfo.CurrentCulture, format, arguments);
}
