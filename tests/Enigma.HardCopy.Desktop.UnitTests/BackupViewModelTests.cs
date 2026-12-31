using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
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
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests;

public sealed class BackupViewModelTests
{
    [Fact]
    public void Generate_IsDisabled_UntilBothAFileAndADestinationAreChosen()
    {
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create();

        Assert.False(viewModel.GenerateCommand.CanExecute(null));
        Assert.False(viewModel.HasFile);
        Assert.False(viewModel.HasOutput);
        Assert.False(viewModel.CancelCommand.CanExecute(null));

        dialogs.FileToBackUp = new FakePickedFile("secret.key", [1, 2, 3]);
        Assert.False(viewModel.GenerateCommand.CanExecute(null));
    }

    [Fact]
    public async Task ChooseFile_PublishesTheNameSizeHashAndEstimate()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(4096);
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create();
        dialogs.FileToBackUp = new FakePickedFile("keys.kdbx", content);

        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasFile);
        Assert.Equal("keys.kdbx", viewModel.FileName);
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(content)), viewModel.Sha256Hex);
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, Strings.BackupBytesFormat, content.Length),
            viewModel.SizeText);
        Assert.NotNull(viewModel.EstimateText);
        Assert.Null(viewModel.Message);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task ChooseFile_WhenTheDialogIsDismissed_ChangesNothing()
    {
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create();
        dialogs.FileToBackUp = null;

        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.False(viewModel.HasFile);
        Assert.Null(viewModel.EstimateText);
        Assert.Null(viewModel.Message);
    }

    [Fact]
    public async Task ChooseFile_WhenTheReadFails_ReportsItAndKeepsNoFile()
    {
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create();
        dialogs.FileToBackUp = FakePickedFile.Failing("locked.key", new IOException("device is busy"));

        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.False(viewModel.HasFile);
        Assert.False(viewModel.GenerateCommand.CanExecute(null));
        Assert.NotNull(viewModel.Message);
        Assert.Equal(MessageSeverity.Error, viewModel.Message.Severity);
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, Strings.BackupReadFailedFormat, UiStrings.FailureUnknown),
            viewModel.Message.Text);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task ChooseFile_WhenItIsTooLarge_NamesTheLimitAndStaysUsable()
    {
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create();
        FakePickedFile huge = FakePickedFile.Failing("disc.iso", new InputTooLargeException("too long"));
        dialogs.FileToBackUp = huge;

        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.Equal(InputLimits.MaxFileSizeInBytes, huge.AcceptedSize);
        Assert.False(viewModel.HasFile);
        Assert.Equal(
            StatusMessage.Error(string.Format(CultureInfo.CurrentCulture, Strings.BackupFileTooLargeFormat, 256)),
            viewModel.Message);

        dialogs.FileToBackUp = new FakePickedFile("secret.key", [1, 2, 3]);
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.True(viewModel.HasFile);
    }

    [Fact]
    public async Task SelectedChunkSize_Change_RecomputesTheEstimate()
    {
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create();
        dialogs.FileToBackUp = new FakePickedFile("keys.kdbx", BackupFixtures.IncompressibleBytes(16384));

        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        string? atMedium = viewModel.EstimateText;

        viewModel.SelectedChunkSize = ChunkSizeOption.For(ChunkSizePreset.Small);

        Assert.NotNull(atMedium);
        Assert.NotNull(viewModel.EstimateText);
        Assert.NotEqual(atMedium, viewModel.EstimateText);
    }

    // The metadata code records the name, and at the smallest size a long one makes every code larger.
    [Fact]
    public async Task TheEstimate_CountsInALongName()
    {
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create();
        viewModel.SelectedChunkSize = ChunkSizeOption.For(ChunkSizePreset.Small);
        byte[] content = BackupFixtures.IncompressibleBytes(60_000);

        dialogs.FileToBackUp = new FakePickedFile("keys.kdbx", content);
        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        string? withAShortName = viewModel.EstimateText;

        dialogs.FileToBackUp = new FakePickedFile(new string('鍵', 255), content);
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.EstimateText);
        Assert.NotEqual(withAShortName, viewModel.EstimateText);
    }

    [Fact]
    public void SelectedChunkSize_RejectsNull()
    {
        (BackupViewModel viewModel, _, _) = Create();

        Assert.Throws<ArgumentNullException>(() => viewModel.SelectedChunkSize = null!);
    }

    [Fact]
    public async Task ASmallFile_RaisesNoLargeInputWarning()
    {
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create();
        dialogs.FileToBackUp = new FakePickedFile("keys.kdbx", BackupFixtures.IncompressibleBytes(2048));

        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.False(viewModel.HasLargeInputWarning);
        Assert.Null(viewModel.LargeInputWarning);
    }

    [Fact]
    public async Task ALargeFile_RaisesTheLargeInputWarning()
    {
        // Sized against the estimator itself rather than a guessed byte count, so the test states the
        // behaviour — "past the threshold, warn" — and not a number that a layout change would invalidate.
        int length = 512 * 1024;
        PageLayout layout = PageLayout.Estimate(length, "big.bin", EncodeOptions.FromPreset(ChunkSizePreset.Small));
        Assert.True(layout.PageCount >= BackupViewModel.LargeInputPageThreshold, "the fixture is not large enough");

        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create();
        dialogs.FileToBackUp = new FakePickedFile("big.bin", BackupFixtures.IncompressibleBytes(length));

        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        viewModel.SelectedChunkSize = ChunkSizeOption.For(ChunkSizePreset.Small);

        Assert.True(viewModel.HasLargeInputWarning);
        Assert.Contains(
            layout.PageCount.ToString(CultureInfo.CurrentCulture),
            viewModel.LargeInputWarning!,
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task ChooseOutput_SuggestsAPdfNameBuiltFromTheChosenFile()
    {
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create();
        dialogs.FileToBackUp = new FakePickedFile("secret.key", [1, 2, 3]);
        dialogs.PdfDestination = new FakeSaveTarget("secret.hardcopy.pdf");

        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        await viewModel.ChooseOutputCommand.ExecuteAsync(null);

        Assert.Equal("secret.hardcopy.pdf", dialogs.SuggestedPdfName);
        Assert.True(viewModel.HasOutput);
        Assert.Equal("/tmp/secret.hardcopy.pdf", viewModel.OutputLocation);
        Assert.True(viewModel.GenerateCommand.CanExecute(null));
    }

    [Fact]
    public async Task Generate_ComposesARealPdf_AndWritesIt()
    {
        byte[] content = BackupFixtures.IncompressibleBytes(1500);
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create(composer: new PdfComposer());
        FakeSaveTarget target = new("secret.hardcopy.pdf");
        dialogs.FileToBackUp = new FakePickedFile("secret.key", content);
        dialogs.PdfDestination = target;

        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        await viewModel.ChooseOutputCommand.ExecuteAsync(null);
        await viewModel.GenerateCommand.ExecuteAsync(null);

        Assert.NotNull(target.Written);
        Assert.Equal("%PDF"u8.ToArray(), target.Written.AsSpan(0, 4).ToArray());
        Assert.NotNull(viewModel.Message);
        Assert.Equal(MessageSeverity.Success, viewModel.Message.Severity);
        Assert.Contains("secret.hardcopy.pdf", viewModel.Message.Text, StringComparison.Ordinal);
        Assert.False(viewModel.IsBusy);
        Assert.Null(viewModel.ProgressText);
    }

    [Fact]
    public async Task Generate_WhenTheWriteFails_ReportsItAsAWriteFailure()
    {
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create();
        dialogs.FileToBackUp = new FakePickedFile("secret.key", [1, 2, 3]);
        dialogs.PdfDestination = new FakeSaveTarget("out.pdf", new UnauthorizedAccessException("read-only volume"));

        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        await viewModel.ChooseOutputCommand.ExecuteAsync(null);
        await viewModel.GenerateCommand.ExecuteAsync(null);

        Assert.NotNull(viewModel.Message);
        Assert.Equal(MessageSeverity.Error, viewModel.Message.Severity);
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, Strings.BackupWriteFailedFormat, UiStrings.FailureAccessDenied),
            viewModel.Message.Text);
    }

    [Fact]
    public async Task Generate_WhenCompositionFails_ReportsItAndWritesNothing()
    {
        FakePdfComposer composer = new()
        {
            OnCompose = _ => throw new InvalidOperationException("the layout does not fit"),
        };
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create(composer: composer);
        FakeSaveTarget target = new("out.pdf");
        dialogs.FileToBackUp = new FakePickedFile("secret.key", [1, 2, 3]);
        dialogs.PdfDestination = target;

        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        await viewModel.ChooseOutputCommand.ExecuteAsync(null);
        await viewModel.GenerateCommand.ExecuteAsync(null);

        Assert.Null(target.Written);
        Assert.NotNull(viewModel.Message);
        Assert.Equal(MessageSeverity.Error, viewModel.Message.Severity);
        Assert.Equal(
            string.Format(CultureInfo.CurrentCulture, Strings.BackupGenerateFailedFormat, UiStrings.FailureUnknown),
            viewModel.Message.Text);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task AFileThatMayNeedMoreCodesThanABackupHolds_IsWarnedAbout_NotRefused()
    {
        int length = (HardCopyFormat.MaxChunkCount * (int)ChunkSizePreset.Small) + 1;
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create();
        dialogs.FileToBackUp = new FakePickedFile("big.bin", new byte[length]);
        dialogs.PdfDestination = new FakeSaveTarget("out.pdf");
        await viewModel.ChooseOutputCommand.ExecuteAsync(null);

        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        viewModel.SelectedChunkSize = ChunkSizeOption.For(ChunkSizePreset.Small);

        Assert.Null(viewModel.EstimateText);
        Assert.Equal(
            string.Format(
                CultureInfo.CurrentCulture,
                Strings.BackupEstimateTooLargeFormat,
                HardCopyFormat.MaxChunkCount + 1,
                HardCopyFormat.MaxChunkCount),
            viewModel.LargeInputWarning);
        Assert.True(viewModel.GenerateCommand.CanExecute(null));
    }

    [Fact]
    public async Task Generate_WhenTheFileNeedsTooManyCodes_SaysHowManyABackupHolds()
    {
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create(
            encoder: new RefusingEncoder(new BackupTooLargeException(123_456)));
        FakeSaveTarget target = new("out.pdf");
        dialogs.FileToBackUp = new FakePickedFile("secret.key", [1, 2, 3]);
        dialogs.PdfDestination = target;

        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        await viewModel.ChooseOutputCommand.ExecuteAsync(null);
        await viewModel.GenerateCommand.ExecuteAsync(null);

        Assert.Null(target.Written);
        Assert.Equal(
            StatusMessage.Error(string.Format(
                CultureInfo.CurrentCulture,
                Strings.BackupTooLargeFormat,
                123_456,
                HardCopyFormat.MaxChunkCount)),
            viewModel.Message);
        Assert.False(viewModel.IsBusy);
    }

    [Fact]
    public async Task AFileThatMayNeedMorePagesThanABackupMayHave_IsWarnedAbout_NotRefused()
    {
        const string name = "big.bin";
        int length = InputLimits.MaxPageCount * 16 * (int)ChunkSizePreset.Medium;
        PageLayout layout = PageLayout.Estimate(length, name, EncodeOptions.FromPreset(ChunkSizePreset.Medium));
        Assert.True(layout.PageCount > InputLimits.MaxPageCount, "the fixture is not large enough");
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create();
        dialogs.FileToBackUp = new FakePickedFile(name, new byte[length]);
        dialogs.PdfDestination = new FakeSaveTarget("out.pdf");
        await viewModel.ChooseOutputCommand.ExecuteAsync(null);

        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        Assert.Equal(
            string.Format(
                CultureInfo.CurrentCulture,
                Strings.BackupEstimateTooManyPagesFormat,
                layout.PageCount,
                InputLimits.MaxPageCount),
            viewModel.LargeInputWarning);
        Assert.True(viewModel.GenerateCommand.CanExecute(null));
    }

    [Fact]
    public async Task Generate_WhenTheFileNeedsTooManyPages_WritesNothing_AndSaysHowManyABackupMayHave()
    {
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create(
            new FakePdfComposer { OnCompose = _ => throw new TooManyPagesException(1_234) });
        FakeSaveTarget target = new("out.pdf");
        dialogs.FileToBackUp = new FakePickedFile("secret.key", [1, 2, 3]);
        dialogs.PdfDestination = target;

        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        await viewModel.ChooseOutputCommand.ExecuteAsync(null);
        await viewModel.GenerateCommand.ExecuteAsync(null);

        Assert.Null(target.Written);
        Assert.Equal(
            StatusMessage.Error(string.Format(
                CultureInfo.CurrentCulture,
                Strings.BackupTooManyPagesFormat,
                1_234,
                InputLimits.MaxPageCount)),
            viewModel.Message);
        Assert.True(viewModel.GenerateCommand.CanExecute(null));
    }

    [Fact]
    public async Task Generate_WhenACodeCannotBeReadBack_WritesNothing_AndSaysWhatToTry()
    {
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create(
            new FakePdfComposer { OnCompose = _ => throw new UnreadableCodeException(7) });
        FakeSaveTarget target = new("out.pdf");
        dialogs.FileToBackUp = new FakePickedFile("secret.key", [1, 2, 3]);
        dialogs.PdfDestination = target;

        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        await viewModel.ChooseOutputCommand.ExecuteAsync(null);
        await viewModel.GenerateCommand.ExecuteAsync(null);

        Assert.Null(target.Written);
        Assert.Equal(
            StatusMessage.Error(string.Format(CultureInfo.CurrentCulture, Strings.BackupUnreadableCodeFormat, 7)),
            viewModel.Message);
        Assert.True(viewModel.GenerateCommand.CanExecute(null));
    }

    // From here on a cancel could only destroy the file being replaced, so none is offered and none gets through.
    [Fact]
    public async Task Generate_OnceItIsWriting_CanNoLongerBeCancelled()
    {
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create();
        bool? couldCancel = null;
        bool? tokenCouldCancel = null;
        FakeSaveTarget target = new("out.pdf")
        {
            Writing = token =>
            {
                couldCancel = viewModel.CancelCommand.CanExecute(null);
                tokenCouldCancel = token.CanBeCanceled;
            },
        };
        dialogs.FileToBackUp = new FakePickedFile("secret.key", [1, 2, 3]);
        dialogs.PdfDestination = target;
        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        await viewModel.ChooseOutputCommand.ExecuteAsync(null);

        await viewModel.GenerateCommand.ExecuteAsync(null);

        Assert.False(couldCancel);
        Assert.False(tokenCouldCancel);
        Assert.NotNull(target.Written);
    }

    [Fact]
    public async Task Generate_WhenCancelled_SaysSo_AndWritesNothing()
    {
        using ManualResetEventSlim composing = new();
        FakePdfComposer composer = new()
        {
            OnCompose = token =>
            {
                composing.Set();
                token.WaitHandle.WaitOne();
            },
        };
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create(composer: composer);
        FakeSaveTarget target = new("out.pdf");
        dialogs.FileToBackUp = new FakePickedFile("secret.key", [1, 2, 3]);
        dialogs.PdfDestination = target;

        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        await viewModel.ChooseOutputCommand.ExecuteAsync(null);

        Task generation = viewModel.GenerateCommand.ExecuteAsync(null);
        composing.Wait(TestContext.Current.CancellationToken);
        Assert.True(viewModel.IsBusy);
        Assert.True(viewModel.CancelCommand.CanExecute(null));
        viewModel.CancelCommand.Execute(null);
        await generation;

        Assert.Null(target.Written);
        Assert.NotNull(viewModel.Message);
        Assert.Equal(MessageSeverity.Information, viewModel.Message.Severity);
        Assert.Equal(Strings.BackupCancelled, viewModel.Message.Text);
        Assert.False(viewModel.IsBusy);
    }

    // The log is what a user sends along with a question. It must not tell what they back up, or where to.
    [Fact]
    public async Task AWrittenBackup_IsLoggedOnce_WithCountsOnly()
    {
        RecordingLogger<BackupViewModel> logger = new();
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create(logger: logger);
        dialogs.FileToBackUp = new FakePickedFile("secret.key", [1, 2, 3]);
        dialogs.PdfDestination = new FakeSaveTarget("out.pdf");

        await viewModel.ChooseFileCommand.ExecuteAsync(null);
        await viewModel.ChooseOutputCommand.ExecuteAsync(null);
        await viewModel.GenerateCommand.ExecuteAsync(null);

        (LogLevel level, string message) = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Information, level);
        Assert.Matches(@"^A backup was written: \d+ codes on \d+ pages\.$", message);
    }

    // No density on offer fails the layout, so the test brings its own.
    [Fact]
    public async Task ADensityThatCannotBeLaidOut_IsAWarning_AndTheUserPicksAnother()
    {
        RecordingLogger<BackupViewModel> logger = new();
        (BackupViewModel viewModel, FakeFileDialogService dialogs, _) = Create(logger: logger);
        dialogs.FileToBackUp = new FakePickedFile("secret.key", [1, 2, 3]);
        await viewModel.ChooseFileCommand.ExecuteAsync(null);

        viewModel.SelectedChunkSize = new ChunkSizeOption((ChunkSizePreset)1, "not on offer");

        Assert.Equal(LogLevel.Warning, Assert.Single(logger.Entries).Level);
        Assert.Null(viewModel.EstimateText);
        Assert.Equal(Strings.BackupEstimateFailed, viewModel.LargeInputWarning);

        viewModel.SelectedChunkSize = ChunkSizeOption.Default;
        Assert.NotNull(viewModel.EstimateText);
        Assert.Null(viewModel.LargeInputWarning);
    }

    [Fact]
    public void Constructor_RejectsMissingDependencies()
    {
        BackupPdfBuilder builder = new(new BackupEncoder(new RandomBackupIdGenerator(), TimeProvider.System), new FakePdfComposer());
        FakeFileDialogService dialogs = new();
        NullLogger<BackupViewModel> logger = NullLogger<BackupViewModel>.Instance;
        PageInteraction interaction = Interaction();

        Assert.Throws<ArgumentNullException>(() => new BackupViewModel(null!, dialogs, logger, interaction));
        Assert.Throws<ArgumentNullException>(() => new BackupViewModel(builder, null!, logger, interaction));
        Assert.Throws<ArgumentNullException>(() => new BackupViewModel(builder, dialogs, null!, interaction));
        Assert.Throws<ArgumentNullException>(() => new BackupViewModel(builder, dialogs, logger, null!));
    }

    private static (BackupViewModel ViewModel, FakeFileDialogService Dialogs, IPdfComposer Composer) Create(
        IPdfComposer? composer = null,
        IBackupEncoder? encoder = null,
        ILogger<BackupViewModel>? logger = null)
    {
        FakeFileDialogService dialogs = new();
        IPdfComposer pdf = composer ?? new FakePdfComposer();
        BackupViewModel viewModel = new(
            new BackupPdfBuilder(
                encoder ?? new BackupEncoder(new FixedBackupIdGenerator(BackupFixtures.BackupId), TimeProvider.System),
                pdf),
            dialogs,
            logger ?? NullLogger<BackupViewModel>.Instance,
            Interaction());

        return (viewModel, dialogs, pdf);
    }

    private static PageInteraction Interaction()
        => new(new FakeProgressOverlay(), new FakeNotificationService(), new FakeConfirmationService());

    /// <summary>An encoder that refuses every file, for a refusal too costly to provoke with a real one.</summary>
    private sealed class RefusingEncoder(Exception refusal) : IBackupEncoder
    {
        public Task<EncodedBackup> EncodeAsync(
            Stream file,
            string fileName,
            EncodeOptions? options = null,
            CancellationToken cancellationToken = default)
            => Task.FromException<EncodedBackup>(refusal);
    }
}
