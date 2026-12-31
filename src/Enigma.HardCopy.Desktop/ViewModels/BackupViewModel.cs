using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.UI;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.HardCopy.Desktop.ViewModels;

/// <summary>
/// The backup page: choose a file, choose how densely to pack the codes, choose where the PDF goes, and
/// generate it.
/// </summary>
/// <remarks>
/// <para>
/// The chosen file is held in memory from the moment it is picked. That is what lets the page show the file's
/// SHA-256 and its page estimate <i>before</i> anything is generated — the two things a user needs in order to
/// decide whether to print at all — and it costs nothing that the encoder was not going to pay anyway, since
/// it reads its input to the end.
/// </para>
/// <para>
/// Progress is reported by stage rather than by percentage. Core's encoder and composer are single calls with
/// no progress callback, so a percentage would be invented; naming the stage is honest and is what makes the
/// wait legible. <see cref="ProgressText"/> and <see cref="Message"/> are this ViewModel's own state;
/// <see cref="IPageInteraction"/> also shows the one on the modal card and the other in the info bar.
/// </para>
/// <para>
/// Every command handler runs on the UI thread, and the CPU-bound work — hashing, encoding, composing — on a
/// background task, so the state mutated after each <c>await</c> is still touched from the UI thread and needs
/// no marshaling.
/// </para>
/// </remarks>
public sealed class BackupViewModel : ObservableObject
{
    /// <summary>
    /// The page count above which the user is warned. Not a limit — those are <see cref="InputLimits"/> and
    /// <see cref="HardCopyFormat.MaxChunkCount"/>, far above it — but the point where printing and re-scanning stops
    /// being a five-minute job and the user should know it before they start.
    /// </summary>
    public const int LargeInputPageThreshold = 20;

    private const int BytesPerMegabyte = 1024 * 1024;

    private readonly IBackupPdfBuilder _builder;
    private readonly IFileDialogService _dialogs;
    private readonly ILogger<BackupViewModel> _logger;
    private readonly IPageInteraction _interaction;

    private SourceFile? _source;
    private ISaveTarget? _output;
    private CancellationTokenSource? _cancellation;

    /// <summary>Initializes a new instance of the <see cref="BackupViewModel"/> class.</summary>
    /// <param name="builder">Turns the chosen file into the printable PDF.</param>
    /// <param name="dialogs">Asks the user for the file and the destination.</param>
    /// <param name="logger">Records failures for diagnosis; the user sees the friendly message instead.</param>
    /// <param name="interaction">Puts a long run behind the modal card, and each outcome in the info bar.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public BackupViewModel(
        IBackupPdfBuilder builder,
        IFileDialogService dialogs,
        ILogger<BackupViewModel> logger,
        IPageInteraction interaction)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(interaction);

        _builder = builder;
        _dialogs = dialogs;
        _logger = logger;
        _interaction = interaction;

        ChooseFileCommand = new AsyncRelayCommand(OnChooseFileAsync, () => !IsBusy);
        ChooseOutputCommand = new AsyncRelayCommand(OnChooseOutputAsync, () => !IsBusy);
        GenerateCommand = new AsyncRelayCommand(OnGenerateAsync, CanGenerate);
        CancelCommand = new RelayCommand(OnCancel, () => _cancellation is not null);
    }

    /// <summary>Gets the barcode-density options offered.</summary>
    public IReadOnlyList<ChunkSizeOption> ChunkSizes => ChunkSizeOption.All;

    /// <summary>
    /// Gets or sets the chosen barcode density. Session-only: it is deliberately not persisted, so every run
    /// starts from the default that the page layout is tuned for.
    /// </summary>
    /// <exception cref="ArgumentNullException">The value is <see langword="null"/>.</exception>
    public ChunkSizeOption SelectedChunkSize
    {
        get;
        set
        {
            ArgumentNullException.ThrowIfNull(value);

            if (SetProperty(ref field, value))
            {
                UpdateEstimate();
            }
        }
    } = ChunkSizeOption.Default;

    /// <summary>Gets a value indicating whether a file has been chosen.</summary>
    public bool HasFile => _source is not null;

    /// <summary>Gets the chosen file's name, or <see langword="null"/> while none is chosen.</summary>
    public string? FileName => _source?.Name;

    /// <summary>Gets the chosen file's size as text, or <see langword="null"/> while none is chosen.</summary>
    public string? SizeText => _source is null
        ? null
        : string.Format(CultureInfo.CurrentCulture, Strings.BackupBytesFormat, _source.Content.Length);

    /// <summary>
    /// Gets the SHA-256 of the chosen file as lower-case hexadecimal — the same value the recovery will check
    /// against, so it can be compared by eye with <c>sha256sum</c>.
    /// </summary>
    public string? Sha256Hex => _source?.Sha256Hex;

    /// <summary>Gets the code and page estimate, or <see langword="null"/> while no file is chosen.</summary>
    public string? EstimateText
    {
        get;
        private set => SetProperty(ref field, value);
    }

    /// <summary>
    /// Gets the warning about a file that will run to many pages, or <see langword="null"/> when there is
    /// nothing to warn about.
    /// </summary>
    public string? LargeInputWarning
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasLargeInputWarning));
            }
        }
    }

    /// <summary>Gets a value indicating whether the page count is worth warning about.</summary>
    public bool HasLargeInputWarning => LargeInputWarning is not null;

    /// <summary>Gets a value indicating whether a destination has been chosen.</summary>
    public bool HasOutput => _output is not null;

    /// <summary>Gets the chosen destination's path, or <see langword="null"/> while none is chosen.</summary>
    public string? OutputLocation => _output?.Location;

    /// <summary>
    /// Gets a value indicating whether a long operation is running. Every command is disabled while it is,
    /// except cancellation.
    /// </summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                ChooseFileCommand.NotifyCanExecuteChanged();
                ChooseOutputCommand.NotifyCanExecuteChanged();
                GenerateCommand.NotifyCanExecuteChanged();
                CancelCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets the stage currently running, or <see langword="null"/> when nothing is.</summary>
    /// <remarks>
    /// Setting it also writes the stage onto the overlay card. Clearing it does not: the card is gone by then.
    /// </remarks>
    public string? ProgressText
    {
        get;
        private set
        {
            if (SetProperty(ref field, value) && value is not null)
            {
                _interaction.ReportStage(value);
            }
        }
    }

    /// <summary>Gets the outcome of the last thing the user asked for, or <see langword="null"/>.</summary>
    /// <remarks>
    /// Setting it to an outcome also publishes that outcome as a notification — exactly once, because this is
    /// the single place the page records one. Clearing it publishes nothing.
    /// </remarks>
    public StatusMessage? Message
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasMessage));

                if (value is not null)
                {
                    _interaction.Publish(value);
                }
            }
        }
    }

    /// <summary>Gets a value indicating whether there is a message to show.</summary>
    public bool HasMessage => Message is not null;

    /// <summary>Gets the command that asks for the file to back up.</summary>
    public AsyncRelayCommand ChooseFileCommand { get; }

    /// <summary>Gets the command that asks where to write the PDF.</summary>
    public AsyncRelayCommand ChooseOutputCommand { get; }

    /// <summary>Gets the command that produces and writes the PDF.</summary>
    public AsyncRelayCommand GenerateCommand { get; }

    /// <summary>Gets the command that cancels the running read or generation.</summary>
    public RelayCommand CancelCommand { get; }

    private bool CanGenerate() => !IsBusy && _source is not null && _output is not null;

    private async Task OnChooseFileAsync()
    {
        IPickedFile? file = await _dialogs.ChooseFileToBackUpAsync();
        if (file is null)
        {
            return;
        }

        await RunAsync(Strings.OverlayReadTitle, token => ReadAsync(file, token));
    }

    private async Task ReadAsync(IPickedFile file, CancellationToken token)
    {
        ProgressText = Strings.BackupStageReading;
        try
        {
            byte[] content = await file.ReadAllBytesAsync(InputLimits.MaxFileSizeInBytes, token);
            string sha256Hex = await Task.Run(() => Convert.ToHexStringLower(SHA256.HashData(content)), token);

            SetSource(new SourceFile(file.Name, content, sha256Hex));
        }
        catch (OperationCanceledException)
        {
            // Whatever was chosen before is still there: only a file that was read replaces it.
            Message = StatusMessage.Information(Strings.BackupReadCancelled);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _logger.LogError(ex, "Reading the file to back up failed.");
            SetSource(null);
            Message = StatusMessage.Error(Format(Strings.BackupReadFailedFormat, FailureMessages.Describe(ex)));
        }
        catch (InputTooLargeException ex)
        {
            _logger.LogWarning(ex, "The chosen file is too large to back up.");
            SetSource(null);
            Message = StatusMessage.Error(
                Format(Strings.BackupFileTooLargeFormat, InputLimits.MaxFileSizeInBytes / BytesPerMegabyte));
        }
    }

    private async Task OnChooseOutputAsync()
    {
        string suggested = _source is null
            ? string.Empty
            : Format(Strings.BackupDefaultPdfNameFormat, Path.GetFileNameWithoutExtension(_source.Name));

        ISaveTarget? target = await _dialogs.ChoosePdfDestinationAsync(suggested);
        if (target is null)
        {
            return;
        }

        Message = null;
        SetOutput(target);
    }

    private async Task OnGenerateAsync()
    {
        if (_source is SourceFile source && _output is ISaveTarget output)
        {
            await RunAsync(Strings.OverlayGenerateTitle, token => GenerateAsync(source, output, token));
        }
    }

    private async Task GenerateAsync(SourceFile source, ISaveTarget output, CancellationToken token)
    {
        try
        {
            BackupPdf pdf = await _builder.BuildAsync(
                source.Content,
                source.Name,
                EncodeOptions.FromPreset(SelectedChunkSize.Preset),
                stage => ProgressText = stage is BackupStage.Encoding
                    ? Strings.BackupStageEncoding
                    : Strings.BackupStageComposing,
                token);

            // The point of no return, so Cancel goes away here. The PDF is in memory and writing it takes a moment:
            // stopping half-way would save nobody any time, and would cost the file being replaced.
            token.ThrowIfCancellationRequested();
            _cancellation = null;
            CancelCommand.NotifyCanExecuteChanged();

            ProgressText = Strings.BackupStageWriting;
            await output.WriteAllBytesAsync(pdf.Content, CancellationToken.None);

            _logger.LogInformation(
                "A backup was written: {CodeCount} codes on {PageCount} pages.",
                pdf.CodeCount,
                pdf.PageCount);
            Message = StatusMessage.Success(
                Format(Strings.BackupSuccessFormat, output.Name, pdf.CodeCount, pdf.PageCount));
        }
        catch (OperationCanceledException)
        {
            Message = StatusMessage.Information(Strings.BackupCancelled);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Encoding and composition are entirely in memory, so an I/O failure can only be the write.
            _logger.LogError(ex, "Writing the backup PDF failed.");
            Message = StatusMessage.Error(Format(Strings.BackupWriteFailedFormat, FailureMessages.Describe(ex)));
        }
        catch (BackupTooLargeException ex)
        {
            _logger.LogWarning(ex, "The chosen file needs more codes than one backup holds.");
            Message = StatusMessage.Error(
                Format(Strings.BackupTooLargeFormat, ex.ChunkCount, HardCopyFormat.MaxChunkCount));
        }
        catch (TooManyPagesException ex)
        {
            _logger.LogWarning(ex, "The chosen file needs more pages than a backup may have.");
            Message = StatusMessage.Error(
                Format(Strings.BackupTooManyPagesFormat, ex.PageCount, InputLimits.MaxPageCount));
        }
        catch (UnreadableCodeException ex)
        {
            _logger.LogError(ex, "A QR symbol did not read back, so no PDF was made.");
            Message = StatusMessage.Error(Format(Strings.BackupUnreadableCodeFormat, ex.CodeIndex));
        }
        catch (Exception ex)
        {
            // A backup that cannot be produced must be reported, not swallowed and not allowed to take the
            // application down with it — this is the outermost frame of a user-initiated operation.
            _logger.LogError(ex, "Producing the backup PDF failed.");
            Message = StatusMessage.Error(Format(Strings.BackupGenerateFailedFormat, FailureMessages.Describe(ex)));
        }
    }

    /// <summary>Runs a cancellable operation behind the overlay card, with every other command disabled.</summary>
    private async Task RunAsync(string title, Func<CancellationToken, Task> work)
    {
        using CancellationTokenSource cancellation = new();
        _cancellation = cancellation;

        IsBusy = true;
        Message = null;
        try
        {
            await _interaction.RunBehindCardAsync(title, () => work(cancellation.Token), CancelCommand);
        }
        finally
        {
            _cancellation = null;
            IsBusy = false;
            ProgressText = null;
        }
    }

    private void OnCancel() => _cancellation?.Cancel();

    private void SetSource(SourceFile? source)
    {
        _source = source;

        OnPropertyChanged(nameof(HasFile));
        OnPropertyChanged(nameof(FileName));
        OnPropertyChanged(nameof(SizeText));
        OnPropertyChanged(nameof(Sha256Hex));
        GenerateCommand.NotifyCanExecuteChanged();
        UpdateEstimate();
    }

    private void SetOutput(ISaveTarget? output)
    {
        _output = output;

        OnPropertyChanged(nameof(HasOutput));
        OnPropertyChanged(nameof(OutputLocation));
        GenerateCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// Recomputes the code and page estimate. Worst case by construction — <see cref="PageLayout.Estimate"/>
    /// assumes the file does not compress — so the printed document never needs more pages than were promised.
    /// </summary>
    private void UpdateEstimate()
    {
        if (_source is null)
        {
            EstimateText = null;
            LargeInputWarning = null;
            return;
        }

        try
        {
            PageLayout layout = PageLayout.Estimate(
                _source.Content.Length,
                _source.Name,
                EncodeOptions.FromPreset(SelectedChunkSize.Preset));

            EstimateText = Format(Strings.BackupEstimateFormat, layout.CodeCount, layout.PageCount);
            LargeInputWarning = layout.PageCount switch
            {
                // Not a refusal, for the same reason as below: this is the worst case.
                > InputLimits.MaxPageCount => Format(
                    Strings.BackupEstimateTooManyPagesFormat,
                    layout.PageCount,
                    InputLimits.MaxPageCount),
                >= LargeInputPageThreshold => Format(Strings.BackupLargeInputWarningFormat, layout.PageCount),
                _ => null,
            };
        }
        catch (BackupTooLargeException ex)
        {
            // Not a refusal yet: the estimate assumes the worst, and a file that compresses well may still fit.
            EstimateText = null;
            LargeInputWarning = Format(
                Strings.BackupEstimateTooLargeFormat,
                ex.ChunkCount,
                HardCopyFormat.MaxChunkCount);
        }
        catch (ArgumentException ex)
        {
            // A density and a page size that cannot be reconciled — reported where the estimate would go,
            // rather than left to fail later at the point of generation. A warning: the user picks another density.
            _logger.LogWarning(ex, "Estimating the page count failed.");
            EstimateText = null;
            LargeInputWarning = Strings.BackupEstimateFailed;
        }
    }

    private static string Format(string format, params object?[] arguments)
        => string.Format(CultureInfo.CurrentCulture, format, arguments);

    /// <summary>The chosen file, as everything downstream of the picker needs it.</summary>
    private sealed record SourceFile(string Name, byte[] Content, string Sha256Hex);
}
