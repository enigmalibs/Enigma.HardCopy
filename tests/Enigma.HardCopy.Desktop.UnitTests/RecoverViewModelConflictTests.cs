using System.Globalization;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.UnitTests.TestDoubles;
using Enigma.HardCopy.Desktop.ViewModels;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI;
using Xunit;
using static Enigma.HardCopy.Desktop.UnitTests.RecoverViewModelFixtures;

namespace Enigma.HardCopy.Desktop.UnitTests;

/// <summary>
/// Codes on the recovery page that contradict each other, and the user's answer.
/// </summary>
public sealed class RecoverViewModelConflictTests
{
    [Fact]
    public async Task AWrongNumberTypedFirst_IsReplacedOnRequest_AndTheFileVerifies()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(3_000);
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        (RecoverViewModel viewModel, FakeFileDialogService dialogs) = Create();
        FakeSaveTarget target = new("secret.key");
        dialogs.RecoveredDestination = target;

        // Code 1, typed as code 2.
        Add(viewModel, BackupFixtures.Renumber(backup.Codes[1], 2, backup.Codes.Count - 1));
        Assert.False(viewModel.HasConflict);
        Assert.Null(viewModel.ConflictText);
        Assert.False(viewModel.UseNewCodeCommand.CanExecute(null));

        Add(viewModel, string.Join('\n', backup.Codes));
        Assert.True(viewModel.HasConflict);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, Strings.RecoverConflictFormat, 2), viewModel.ConflictText);

        viewModel.UseNewCodeCommand.Execute(null);
        Assert.False(viewModel.HasConflict);
        Assert.False(viewModel.KeepFirstCodeCommand.CanExecute(null));

        await viewModel.AssembleCommand.ExecuteAsync(null);
        Assert.Equal(content, target.Written);
    }

    [Fact]
    public async Task KeepFirstCode_AnswersTheQuestionAndChangesNothing()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(3_000));
        (RecoverViewModel viewModel, _) = Create();
        Add(viewModel, backup.Codes[2]);
        Add(viewModel, BackupFixtures.Renumber(backup.Codes[1], 2, backup.Codes.Count - 1));
        string missing = viewModel.Progress.MissingText;

        viewModel.KeepFirstCodeCommand.Execute(null);

        Assert.False(viewModel.HasConflict);
        Assert.Equal(missing, viewModel.Progress.MissingText);
        Assert.Equal(
            StatusMessage.Information(string.Format(CultureInfo.CurrentCulture, Strings.RecoverConflictKeptFormat, 2)),
            viewModel.Activity[0]);
    }

    // Replacing a code invalidates the verdict on the file it was part of.
    [Fact]
    public async Task UseNewCode_WithdrawsTheOfferToSaveAnyway()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(3_000));
        (RecoverViewModel viewModel, _) = Create();
        Add(viewModel, BackupFixtures.Renumber(backup.Codes[1], 2, backup.Codes.Count - 1));
        Add(viewModel, string.Join('\n', backup.Codes));
        await viewModel.AssembleCommand.ExecuteAsync(null);
        Assert.True(viewModel.Progress.HasUnverified);

        viewModel.UseNewCodeCommand.Execute(null);

        Assert.False(viewModel.Progress.HasUnverified);
        Assert.True(viewModel.Progress.IsComplete);
    }

    [Fact]
    public async Task AWrongTotalTypedFirst_IsOutvoted_AndTheLogSaysSo()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(3_000));
        int total = backup.Codes.Count - 1;
        (RecoverViewModel viewModel, _) = Create();
        Add(viewModel, BackupFixtures.Renumber(backup.Codes[1], 1, total + 9));

        Add(viewModel, string.Join('\n', backup.Codes));

        Assert.True(viewModel.Progress.IsComplete);
        Assert.Equal(
            StatusMessage.Warning(string.Format(CultureInfo.CurrentCulture, Strings.RecoverTotalChangedFormat, total)),
            viewModel.Activity[0]);
    }
}
