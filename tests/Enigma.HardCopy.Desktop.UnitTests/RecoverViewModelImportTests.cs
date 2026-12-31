using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.Services;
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
/// Importing scanned pages on the recovery page.
/// </summary>
public sealed class RecoverViewModelImportTests
{
    [Fact]
    public async Task ImportImages_ReadsTheCodesOffThePages()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(600);
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        (RecoverViewModel viewModel, FakeFileDialogService dialogs) = Create();
        dialogs.Images = [.. backup.Codes.Select((code, index) =>
            new FakePickedFile($"page-{index}.png", BackupFixtures.RenderPng(code)))];

        await viewModel.ImportImagesCommand.ExecuteAsync(null);

        Assert.True(viewModel.Progress.IsComplete);
        Assert.Equal(BackupFixtures.BackupId, viewModel.Progress.BackupId);
        Assert.True(viewModel.AssembleCommand.CanExecute(null));
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task ImportFiles_IsTheSamePathAsThePicker_ForDroppedFiles()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(600);
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        (RecoverViewModel viewModel, _) = Create();
        IReadOnlyList<IPickedFile> dropped = [.. backup.Codes.Select((code, index) =>
            new FakePickedFile($"drop-{index}.png", BackupFixtures.RenderPng(code)))];

        await viewModel.ImportFilesCommand.ExecuteAsync(dropped);

        Assert.True(viewModel.Progress.IsComplete);
    }

    [Fact]
    public async Task ImportImages_WhenAFileIsNotAnImage_SaysSo()
    {
        (RecoverViewModel viewModel, FakeFileDialogService dialogs) = Create();
        dialogs.Images = [new FakePickedFile("notes.txt", Encoding.UTF8.GetBytes("this is not a picture"))];

        await viewModel.ImportImagesCommand.ExecuteAsync(null);

        Assert.Single(viewModel.Activity);
        Assert.Equal(MessageSeverity.Error, viewModel.Activity[0].Severity);
        Assert.Contains("notes.txt", viewModel.Activity[0].Text, StringComparison.Ordinal);
        Assert.False(viewModel.Progress.HasAnyCode);
    }

    [Fact]
    public async Task AnImportedImage_ChangesTheActivityListOnce()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(600));
        (RecoverViewModel viewModel, FakeFileDialogService dialogs) = Create();
        dialogs.Images = [.. backup.Codes.Take(2).Select(code => new FakePickedFile("page.png", BackupFixtures.RenderPng(code)))];
        int changes = 0;
        viewModel.Activity.CollectionChanged += (_, _) => changes++;

        await viewModel.ImportImagesCommand.ExecuteAsync(null);

        // Per image: what was found in it, and the one code.
        Assert.Equal(2, changes);
        Assert.Equal(4, viewModel.Activity.Count);
    }

    /// <summary>What reading an image can end with: the file's faults, and a decoder's, which can be anything.</summary>
    public static TheoryData<Exception> ReadFailures =>
    [
        new IOException("the scanner went away"),
        new IndexOutOfRangeException("a malformed picture"),
        new OutOfMemoryException(),
    ];

    [Theory]
    [MemberData(nameof(ReadFailures), DisableDiscoveryEnumeration = true)]
    public async Task ImportImages_WhenOneFileCannotBeRead_ReportsItAndKeepsGoing(Exception failure)
    {
        byte[] content = BackupFixtures.IncompressibleBytes(600);
        EncodedBackup backup = await BackupFixtures.EncodeAsync(content);
        (RecoverViewModel viewModel, FakeFileDialogService dialogs) = Create();
        dialogs.Images =
        [
            FakePickedFile.Failing("page-1.png", failure),
            new FakePickedFile("page-2.png", BackupFixtures.RenderPng(backup.Codes[0])),
        ];

        await viewModel.ImportImagesCommand.ExecuteAsync(null);

        Assert.Contains(
            StatusMessage.Error(string.Format(
                CultureInfo.CurrentCulture,
                Strings.RecoverImageFailedFormat,
                "page-1.png",
                UiStrings.FailureUnknown)),
            viewModel.Activity);
        Assert.True(viewModel.Progress.HasMetadata);
    }

    [Fact]
    public async Task ImportImages_WhenOneIsTooLarge_NamesTheLimitsAndKeepsGoing()
    {
        EncodedBackup backup = await BackupFixtures.EncodeAsync(BackupFixtures.IncompressibleBytes(600));
        (RecoverViewModel viewModel, FakeFileDialogService dialogs) = Create();
        FakePickedFile huge = FakePickedFile.Failing("poster.png", new InputTooLargeException("too many pixels"));
        dialogs.Images = [huge, new FakePickedFile("page-2.png", BackupFixtures.RenderPng(backup.Codes[0]))];

        await viewModel.ImportImagesCommand.ExecuteAsync(null);

        Assert.Equal(InputLimits.MaxImageFileSizeInBytes, huge.AcceptedSize);
        Assert.Contains(
            StatusMessage.Error(string.Format(
                CultureInfo.CurrentCulture,
                Strings.RecoverImageTooLargeFormat,
                "poster.png",
                256,
                150)),
            viewModel.Activity);
        Assert.True(viewModel.Progress.HasMetadata);
    }
}
