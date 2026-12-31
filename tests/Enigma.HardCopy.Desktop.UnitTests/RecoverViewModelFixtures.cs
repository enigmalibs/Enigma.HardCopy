using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.Desktop.UnitTests.TestDoubles;
using Enigma.HardCopy.Desktop.ViewModels;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Recovery;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests;

/// <summary>
/// The recovery page's ViewModel on doubles, and codes going into it the way a user pastes them.
/// </summary>
internal static class RecoverViewModelFixtures
{
    internal static void Add(RecoverViewModel viewModel, string codes)
    {
        viewModel.ManualEntry = codes;
        viewModel.AddCodesCommand.Execute(null);
    }

    internal static (RecoverViewModel ViewModel, FakeFileDialogService Dialogs) Create()
    {
        FakeFileDialogService dialogs = new();
        FakeConfirmationService confirmations = new();
        RecoverViewModel viewModel = new(
            dialogs,
            NullLogger<RecoverViewModel>.Instance,
            Progress(),
            Writer(dialogs, confirmations),
            new PageInteraction(new FakeProgressOverlay(), new FakeNotificationService(), confirmations));

        return (viewModel, dialogs);
    }

    /// <summary>A recovery of its own, in this application's words.</summary>
    internal static RecoveryProgress Progress()
        => new(RecoveryTexts.Wording, NullLogger<RecoveryProgress>.Instance);

    /// <summary>The shared writer, in this application's words, over the page's own doubles.</summary>
    internal static RecoveredFileWriter Writer(IRecoveredFileSaver saver, IConfirmationService confirmations)
        => new(saver, confirmations, RecoveryTexts.Wording, NullLogger<RecoveredFileWriter>.Instance);

    /// <summary>
    /// Builds a session holding every data code plus a metadata block that records the wrong hash — a recovery
    /// that rebuilds bytes which are provably not the file that was backed up.
    /// </summary>
    internal static async Task<MismatchedRecovery> CreateWithMismatchedHashAsync()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(600);
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        BackupMetadata tampered = backup.Metadata with { Sha256Hex = new string('0', 64) };
        (RecoverViewModel viewModel, FakeFileDialogService dialogs) = Create();

        AddCodes(viewModel, [.. backup.Codes.Skip(1)]);
        AddCodes(viewModel, [BackupFixtures.MetadataCodeWith(backup, tampered)]);
        Assert.True(viewModel.Progress.IsComplete);

        return new MismatchedRecovery(viewModel, dialogs, backup, tampered, content);
    }

    /// <summary>Feeds codes in the way a user pasting them does — one text block, split by the ViewModel.</summary>
    internal static void AddCodes(RecoverViewModel viewModel, IReadOnlyList<string> codes)
    {
        viewModel.ManualEntry = string.Join(Environment.NewLine, codes);
        viewModel.AddCodesCommand.Execute(null);
    }

    internal static int ReceivedChunks(RecoverViewModel viewModel)
        => viewModel.Progress.CodesText == Strings.RecoverChunksUnknown
            ? 0
            : int.Parse(viewModel.Progress.CodesText.Split(' ')[0], CultureInfo.CurrentCulture);

    /// <summary>A recovery sitting on rebuilt bytes whose hash does not match what the backup recorded.</summary>
    internal sealed record MismatchedRecovery(
        RecoverViewModel ViewModel,
        FakeFileDialogService Dialogs,
        EncodedBackup Backup,
        BackupMetadata Tampered,
        byte[] Content);
}
