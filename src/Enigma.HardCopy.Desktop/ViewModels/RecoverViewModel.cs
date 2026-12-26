using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.UI;
using Enigma.HardCopy.UI.Recovery;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.HardCopy.Desktop.ViewModels;

/// <summary>
/// The recovery page: feed codes in from scanned images or from the keyboard until nothing is missing, then
/// rebuild the file and check it against the hash the backup recorded.
/// </summary>
/// <remarks>
/// <para>
/// Both input paths — imported images and typed text — feed <b>one</b> recovery (<see cref="Progress"/>), which is
/// what makes a mixed recovery work: eleven codes off a photograph and the twelfth typed in by hand is the
/// normal case when a symbol refuses to read.
/// </para>
/// <para>
/// <b>A hash mismatch never saves silently.</b> The rebuilt bytes are held back, the two hashes are shown side
/// by side, and only an explicit second action writes them — under a message that says they are not the file
/// that was backed up. That refusal is the point of the whole application, so it is a state of the recovery rather
/// than a detail of a dialog. Since the second action is still one click, it is also guarded by a confirmation that
/// names both hashes — see <see cref="RecoveredFileWriter"/>. Declining leaves the offer exactly where it was.
/// </para>
/// <para>
/// Command handlers run on the UI thread; the CPU-bound work — barcode reading, decompression, hashing — runs on
/// background tasks. The state and the activity log are therefore only ever touched from the UI
/// thread, and need no marshaling.
/// </para>
/// </remarks>
public sealed class RecoverViewModel : ObservableObject
{
    /// <summary>
    /// How many activity entries are kept. Importing a large backup produces one line per code, and the
    /// interesting ones are the recent ones — the collection is trimmed from the far end rather than growing
    /// without limit.
    /// </summary>
    public const int MaxActivityEntries = 500;

    private const int BytesPerMegabyte = 1024 * 1024;
    private const int PixelsPerMegapixel = 1_000_000;

    private readonly IFileDialogService _dialogs;
    private readonly ILogger<RecoverViewModel> _logger;
    private readonly IProgressOverlay _overlay;
    private readonly INotificationService _notifications;
    private readonly IConfirmationService _confirmations;
    private readonly RecoveredFileWriter _writer;

    private CancellationTokenSource? _import;
    private int? _knownTotal;

    /// <summary>Initializes a new instance of the <see cref="RecoverViewModel"/> class.</summary>
    /// <param name="dialogs">Asks the user for the images to import.</param>
    /// <param name="logger">Records failures for diagnosis; the user sees the friendly message instead.</param>
    /// <param name="overlay">Puts a long run behind a modal card carrying its stage.</param>
    /// <param name="notifications">Carries each outcome to the window's info bar.</param>
    /// <param name="confirmations">Asks before the codes read so far are thrown away.</param>
    /// <param name="writer">Saves the recovered file, and asks first when it did not verify.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public RecoverViewModel(
        IFileDialogService dialogs,
        ILogger<RecoverViewModel> logger,
        IProgressOverlay overlay,
        INotificationService notifications,
        IConfirmationService confirmations,
        RecoveredFileWriter writer)
    {
        ArgumentNullException.ThrowIfNull(dialogs);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(overlay);
        ArgumentNullException.ThrowIfNull(notifications);
        ArgumentNullException.ThrowIfNull(confirmations);
        ArgumentNullException.ThrowIfNull(writer);

        _dialogs = dialogs;
        _logger = logger;
        _overlay = overlay;
        _notifications = notifications;
        _confirmations = confirmations;
        _writer = writer;

        ImportImagesCommand = new AsyncRelayCommand(OnImportImagesAsync, () => !IsBusy);
        ImportFilesCommand = new AsyncRelayCommand<IReadOnlyList<IPickedFile>>(OnImportFilesAsync, _ => !IsBusy);
        AddCodesCommand = new RelayCommand(OnAddCodes, CanAddCodes);
        AssembleCommand = new AsyncRelayCommand(OnAssembleAsync, CanAssemble);
        SaveAnywayCommand = new AsyncRelayCommand(OnSaveAnywayAsync, () => !IsBusy && Progress.HasUnverified);
        StartOverCommand = new AsyncRelayCommand(OnStartOverAsync, () => !IsBusy);
        CancelCommand = new RelayCommand(OnCancel, () => _import is not null);
        UseNewCodeCommand = new RelayCommand(OnUseNewCode, () => !IsBusy && HasConflict);
        KeepFirstCodeCommand = new RelayCommand(OnKeepFirstCode, () => !IsBusy && HasConflict);

        // The page owns the recovery, so the subscription goes when both do.
        Progress.PropertyChanged += OnProgressChanged;
    }

    /// <summary>Gets the recovery itself: what is in, what is missing, and a rebuilt file that did not verify.</summary>
    public RecoveryProgress Progress { get; } = new(RecoveryTexts.Wording);

    /// <summary>Gets what has happened so far, newest first.</summary>
    public ObservableCollection<StatusMessage> Activity { get; } = [];

    /// <summary>Gets or sets the code text typed or pasted by the user.</summary>
    public string? ManualEntry
    {
        get;
        set
        {
            if (SetProperty(ref field, value))
            {
                AddCodesCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets a value indicating whether two different codes claim the same number.</summary>
    /// <remarks>
    /// Only the user can settle it, by looking at the paper: the number of a code is not covered by its checksum, so both
    /// codes are intact and one of them says it is something it is not — a slip of the finger, usually.
    /// </remarks>
    public bool HasConflict => Progress.ConflictingIndex is not null;

    /// <summary>
    /// Gets the question the first open conflict asks, or <see langword="null"/> when there is none. The next one, if
    /// any, follows once it is answered.
    /// </summary>
    public string? ConflictText => Progress.ConflictingIndex is int index
        ? Format(Strings.RecoverConflictFormat, index)
        : null;

    /// <summary>Gets a value indicating whether a long operation is running.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                ImportImagesCommand.NotifyCanExecuteChanged();
                ImportFilesCommand.NotifyCanExecuteChanged();
                AddCodesCommand.NotifyCanExecuteChanged();
                AssembleCommand.NotifyCanExecuteChanged();
                SaveAnywayCommand.NotifyCanExecuteChanged();
                StartOverCommand.NotifyCanExecuteChanged();
                CancelCommand.NotifyCanExecuteChanged();
                UseNewCodeCommand.NotifyCanExecuteChanged();
                KeepFirstCodeCommand.NotifyCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets the stage currently running, or <see langword="null"/> when nothing is.</summary>
    /// <remarks>
    /// Setting it also writes the stage onto the overlay card. Clearing it does not: the card is about to be
    /// taken down by the same <c>finally</c> that cleared this.
    /// </remarks>
    public string? ProgressText
    {
        get;
        private set
        {
            if (SetProperty(ref field, value) && value is not null)
            {
                _overlay.Update(value);
            }
        }
    }

    /// <summary>Gets the outcome of the last thing the user asked for, or <see langword="null"/>.</summary>
    /// <remarks>
    /// Setting it to an outcome also publishes that outcome as a notification — exactly once, because this is
    /// the single place the page records one. Clearing it publishes nothing, and the activity log is
    /// deliberately not published: it is a record to scroll, not a banner.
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
                    _notifications.Publish(value);
                }
            }
        }
    }

    /// <summary>Gets a value indicating whether there is a message to show.</summary>
    public bool HasMessage => Message is not null;

    /// <summary>Gets the command that asks for scanned pages to import.</summary>
    public AsyncRelayCommand ImportImagesCommand { get; }

    /// <summary>
    /// Gets the command that imports files the user already chose — what a drag-and-drop gesture invokes, the
    /// picker having been bypassed.
    /// </summary>
    public AsyncRelayCommand<IReadOnlyList<IPickedFile>> ImportFilesCommand { get; }

    /// <summary>Gets the command that offers the typed text to the session.</summary>
    public RelayCommand AddCodesCommand { get; }

    /// <summary>Gets the command that rebuilds the file and, when it verifies, saves it.</summary>
    public AsyncRelayCommand AssembleCommand { get; }

    /// <summary>Gets the command that writes a rebuilt file whose hash did not match.</summary>
    public AsyncRelayCommand SaveAnywayCommand { get; }

    /// <summary>Gets the command that discards the session and starts a new recovery.</summary>
    public AsyncRelayCommand StartOverCommand { get; }

    /// <summary>Gets the command that stops the running import after the image it is at.</summary>
    public RelayCommand CancelCommand { get; }

    /// <summary>Gets the command that answers an open conflict with the code that came last.</summary>
    public RelayCommand UseNewCodeCommand { get; }

    /// <summary>Gets the command that answers an open conflict with the code that came first.</summary>
    public RelayCommand KeepFirstCodeCommand { get; }

    /// <summary>
    /// Splits typed or pasted text into candidate codes, on the leading <c>EHC1</c> of each.
    /// </summary>
    /// <param name="text">The text as the user entered it.</param>
    /// <returns>One entry per code found, in order. Empty when the text holds no code at all.</returns>
    /// <remarks>
    /// Splitting on line breaks would be wrong in both directions: a single code pasted out of a text editor
    /// arrives wrapped across several lines, and several codes arrive one per line. The format's own prefix is
    /// the only boundary that is right in both cases. Whatever whitespace and case survive the split are
    /// normalized by the session.
    /// </remarks>
    public static IReadOnlyList<string> SplitCodes(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        List<string> codes = [];
        int start = text.IndexOf(HardCopyFormat.Prefix, StringComparison.OrdinalIgnoreCase);
        while (start >= 0)
        {
            int next = text.IndexOf(
                HardCopyFormat.Prefix,
                start + HardCopyFormat.Prefix.Length,
                StringComparison.OrdinalIgnoreCase);

            codes.Add(next < 0 ? text[start..] : text[start..next]);
            start = next;
        }

        return codes;
    }

    private bool CanAddCodes() => !IsBusy && !string.IsNullOrWhiteSpace(ManualEntry);

    private bool CanAssemble() => !IsBusy && Progress.IsComplete;

    private async Task OnImportImagesAsync()
    {
        IReadOnlyList<IPickedFile> images = await _dialogs.ChooseImagesAsync();

        await ImportAsync(images);
    }

    private Task OnImportFilesAsync(IReadOnlyList<IPickedFile>? files) => ImportAsync(files ?? []);

    private async Task ImportAsync(IReadOnlyList<IPickedFile> images)
    {
        if (images.Count == 0)
        {
            return;
        }

        using CancellationTokenSource cancellation = new();
        _import = cancellation;

        Progress.DiscardUnverified();
        Message = null;

        int imported = 0;
        try
        {
            await RunAsync(
                Strings.OverlayImportTitle,
                Strings.RecoverStageImporting,
                async () =>
                {
                    foreach (IPickedFile image in images)
                    {
                        cancellation.Token.ThrowIfCancellationRequested();
                        await ImportOneAsync(image, cancellation.Token);
                        imported++;
                    }
                },
                CancelCommand);
        }
        catch (OperationCanceledException)
        {
            // The images that were read stay read: their codes are as good as any others.
            Message = StatusMessage.Information(
                Format(Strings.RecoverImportCancelledFormat, imported, images.Count));
        }
        finally
        {
            _import = null;
            CancelCommand.NotifyCanExecuteChanged();
            Progress.Refresh();
        }
    }

    private void OnCancel() => _import?.Cancel();

    private async Task ImportOneAsync(IPickedFile image, CancellationToken cancellationToken)
    {
        try
        {
            byte[] bytes = await image.ReadAllBytesAsync(InputLimits.MaxImageFileSizeInBytes, cancellationToken);
            ImageScanResult scan = await Progress.AddImageAsync(bytes, cancellationToken);

            Append(Summarize(image.Name, scan));
            foreach (AddCodeResult result in scan.Results)
            {
                Append(OutcomeMessages.Describe(result));
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // One unreadable file out of a batch must not abandon the rest: the user selected a folder full of
            // scans, and the other pages still advance the recovery.
            _logger.LogError(ex, "Reading the imported image {Image} failed.", image.Name);
            Append(StatusMessage.Error(Format(Strings.RecoverImageFailedFormat, image.Name, ex.Message)));
        }
        catch (InputTooLargeException ex)
        {
            _logger.LogWarning(ex, "The imported image {Image} is too large.", image.Name);
            Append(StatusMessage.Error(Format(
                Strings.RecoverImageTooLargeFormat,
                image.Name,
                InputLimits.MaxImageFileSizeInBytes / BytesPerMegabyte,
                InputLimits.MaxImagePixelCount / PixelsPerMegapixel)));
        }
    }

    private void OnAddCodes()
    {
        IReadOnlyList<string> codes = SplitCodes(ManualEntry);
        if (codes.Count == 0)
        {
            Message = StatusMessage.Error(string.IsNullOrWhiteSpace(ManualEntry)
                ? Strings.RecoverManualEmpty
                : Strings.RecoverManualNoCodesFound);
            return;
        }

        Progress.DiscardUnverified();
        Message = null;
        foreach (string code in codes)
        {
            Append(OutcomeMessages.Describe(Progress.AddCode(code)));
        }

        ManualEntry = null;
        Progress.Refresh();
    }

    private void OnUseNewCode()
    {
        if (Progress.ConflictingIndex is int index)
        {
            Message = null;
            Append(StatusMessage.Information(Format(Strings.RecoverConflictReplacedFormat, index)));
            Progress.UseNewCode();
        }
    }

    private void OnKeepFirstCode()
    {
        if (Progress.ConflictingIndex is int index)
        {
            Append(StatusMessage.Information(Format(Strings.RecoverConflictKeptFormat, index)));
            Progress.KeepFirstCode();
        }
    }

    private async Task OnAssembleAsync()
    {
        Message = null;

        AssemblyResult? assembled = null;
        await RunAsync(
            Strings.OverlayAssembleTitle,
            Strings.RecoverStageAssembling,
            async () => assembled = await Progress.AssembleAsync());

        if (assembled is not { } result)
        {
            return;
        }

        StatusMessage described = OutcomeMessages.Describe(result);
        Append(described);

        if (result.HashVerified)
        {
            if (!await SaveAsync(result) && Message is null)
            {
                Message = described;
            }

            return;
        }

        if (result.Outcome is AssemblyOutcome.HashMismatch)
        {
            Progress.HoldUnverified(result);
        }

        Message = described;
    }

    private async Task OnSaveAnywayAsync()
    {
        if (Progress.Unverified is { } unverified && await SaveAsync(unverified))
        {
            // The decision has been made and acted on; leaving the button there would only invite a second
            // copy of the same unverified bytes.
            Progress.DiscardUnverified();
        }
    }

    private async Task<bool> SaveAsync(AssemblyResult result)
    {
        RecoveredFileSave save = await _writer.SaveAsync(
            result,
            write => RunAsync(Strings.OverlaySaveTitle, Strings.RecoverStageWriting, write));

        if (save.Message is not null)
        {
            Append(save.Message);
            Message = save.Message;
        }

        return save.IsSaved;
    }

    /// <summary>
    /// Runs a long operation behind the overlay card, and takes the card down however it ends.
    /// </summary>
    private async Task RunAsync(string title, string stage, Func<Task> work, ICommand? cancel = null)
    {
        IsBusy = true;
        try
        {
            // Raised before the stage is named: an Update that arrives before the card does is a no-op.
            await _overlay.ShowAsync(title, cancel);
            ProgressText = stage;
            await work();
        }
        finally
        {
            IsBusy = false;
            ProgressText = null;
            await _overlay.HideAsync();
        }
    }

    private async Task OnStartOverAsync()
    {
        // Only a session that has actually read something is worth guarding: asking to confirm the discarding
        // of nothing is noise, and this button is the one a user reaches for between two recoveries.
        if (Progress.HasAnyCode && !await _confirmations.ConfirmDiscardAsync())
        {
            return;
        }

        // Emptied first: the log is about the recovery that is being thrown away.
        Activity.Clear();
        ManualEntry = null;
        Message = null;
        Progress.Reset();
    }

    private static StatusMessage Summarize(string name, ImageScanResult scan)
    {
        if (!scan.IsImageReadable)
        {
            return StatusMessage.Error(Format(Strings.RecoverImageUnreadableFormat, name));
        }

        if (scan.CodesFound == 0)
        {
            return StatusMessage.Warning(Format(Strings.RecoverImageNoCodesFormat, name));
        }

        string text = Format(Strings.RecoverImageScannedFormat, name, scan.CodesFound, scan.AcceptedCount);

        return scan.AcceptedCount > 0 ? StatusMessage.Success(text) : StatusMessage.Information(text);
    }

    private void Append(StatusMessage entry)
    {
        Activity.Insert(0, entry);
        while (Activity.Count > MaxActivityEntries)
        {
            Activity.RemoveAt(Activity.Count - 1);
        }
    }

    private void OnProgressChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(RecoveryProgress.TotalChunks):
                ReportNewTotal();
                break;
            case nameof(RecoveryProgress.IsComplete):
                AssembleCommand.NotifyCanExecuteChanged();
                break;
            case nameof(RecoveryProgress.HasUnverified):
                SaveAnywayCommand.NotifyCanExecuteChanged();
                break;
            case nameof(RecoveryProgress.ConflictingIndex):
                OnPropertyChanged(nameof(HasConflict));
                OnPropertyChanged(nameof(ConflictText));
                UseNewCodeCommand.NotifyCanExecuteChanged();
                KeepFirstCodeCommand.NotifyCanExecuteChanged();
                break;
        }
    }

    /// <summary>
    /// Says so when most codes turn out to claim another total: codes that were in are missing again then, and
    /// unexplained, that would look like the application losing them.
    /// </summary>
    private void ReportNewTotal()
    {
        int? previous = _knownTotal;
        _knownTotal = Progress.TotalChunks;

        if (previous is not null && _knownTotal is int total && total != previous)
        {
            Append(StatusMessage.Warning(Format(Strings.RecoverTotalChangedFormat, total)));
        }
    }

    private static string Format(string format, params object?[] arguments)
        => string.Format(CultureInfo.CurrentCulture, format, arguments);
}
