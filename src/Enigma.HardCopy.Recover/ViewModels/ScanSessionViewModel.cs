using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.Recover.Resources;
using Enigma.HardCopy.Recover.Services;
using Enigma.HardCopy.UI;
using Enigma.HardCopy.UI.Recovery;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.HardCopy.Recover.ViewModels;

/// <summary>
/// The application's one screen: a scan session that collects codes from the camera, in any order, until the file
/// can be rebuilt — and saved, or, for a check, verified and let go.
/// </summary>
/// <remarks>
/// <para>
/// <b>Core does the recovering.</b> Every code goes into one recovery (<see cref="Progress"/>), which adopts the backup
/// ID from the first code it verifies and refuses anything from another backup from then on — which is the whole of
/// "do not mix codes from different files". This ViewModel runs the camera and turns what the recovery reports into
/// feedback.
/// </para>
/// <para>
/// <b>Each distinct text is handled once.</b> The camera reports a code again on every frame it is in view, many
/// times a second. A text already handled in this session — accepted, refused or duplicate — is ignored without a
/// word, so a code held in view does not stutter the haptics or repeat a warning banner.
/// </para>
/// <para>
/// <b>A hash mismatch never saves silently.</b> As in the desktop app, the rebuilt bytes are held back and only an
/// explicit, confirmed second action writes them.
/// </para>
/// <para>
/// <b>A session either recovers or checks.</b> The two scan alike and differ only once every code is in: a
/// recovery offers to save the file; a check rebuilds it in memory, compares its SHA-256 with the one the backup
/// recorded, says whether the printout is sound, and lets the bytes go. A check never reaches the save picker.
/// </para>
/// <para>
/// <b>Nothing outlives the process.</b> The session, the texts seen and any rebuilt bytes live in this object only;
/// starting a new session drops them.
/// </para>
/// </remarks>
public sealed class ScanSessionViewModel : ObservableObject
{
    private readonly ICameraScanner _scanner;
    private readonly IHapticFeedback _haptics;
    private readonly RecoveredFileWriter _writer;
    private readonly IUserInteraction _interaction;
    private readonly ILogger<ScanSessionViewModel> _logger;

    /// <summary>
    /// The codes handled in this session, so that a code held in view is handled once. Digests, not texts: the texts are the
    /// secret, and long.
    /// </summary>
    private readonly HashSet<string> _seen = new(StringComparer.Ordinal);

    /// <summary>Those of <see cref="_seen"/> that were refused. They are forgotten when the camera stops.</summary>
    private readonly HashSet<string> _refused = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="ScanSessionViewModel"/> class.</summary>
    /// <param name="scanner">The camera.</param>
    /// <param name="haptics">The tick in the user's hand for each code.</param>
    /// <param name="progress">The recovery itself. The page owns it: no other object may use the same one.</param>
    /// <param name="writer">Saves the recovered file, and asks first when it did not verify.</param>
    /// <param name="interaction">
    /// Carries what the user must not miss to the info bar, and asks before the codes read so far are thrown away.
    /// </param>
    /// <param name="logger">Records failures for diagnosis; never a code's text.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public ScanSessionViewModel(
        ICameraScanner scanner,
        IHapticFeedback haptics,
        RecoveryProgress progress,
        RecoveredFileWriter writer,
        IUserInteraction interaction,
        ILogger<ScanSessionViewModel> logger)
    {
        ArgumentNullException.ThrowIfNull(scanner);
        ArgumentNullException.ThrowIfNull(haptics);
        ArgumentNullException.ThrowIfNull(progress);
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(interaction);
        ArgumentNullException.ThrowIfNull(logger);

        _scanner = scanner;
        _haptics = haptics;
        _writer = writer;
        _interaction = interaction;
        _logger = logger;
        Progress = progress;
        Switches = new CameraSwitchesViewModel(scanner);

        StartScanningCommand = new AsyncRelayCommand(OnStartScanningAsync, () => State is ScanState.Ready && !IsBusy);
        StartCheckCommand = new AsyncRelayCommand(OnStartCheckAsync, () => CanStartCheck && !IsBusy);
        StopScanningCommand = new RelayCommand(OnStopScanning, () => State is ScanState.Scanning);
        SaveCommand = new AsyncRelayCommand(OnSaveAsync, () => CanSave && !IsBusy);
        SaveAnywayCommand = new AsyncRelayCommand(OnSaveAnywayAsync, () => Progress.HasUnverified && !IsBusy);
        VerifyCommand = new AsyncRelayCommand(OnVerifyAsync, () => State is ScanState.Complete && IsChecking && !IsBusy);
        NewSessionCommand = new AsyncRelayCommand(OnNewSessionAsync, () => State is not ScanState.Starting && !IsBusy);

        // The ViewModel is a singleton that lives as long as the process, exactly like the scanner, so the
        // subscription never needs undoing.
        _scanner.CodesScanned += OnCodesScanned;
        _scanner.CameraLost += OnCameraLost;
        Progress.PropertyChanged += OnProgressChanged;
    }

    /// <summary>Gets the recovery itself: what is in, what is missing, and a rebuilt file that did not verify.</summary>
    public RecoveryProgress Progress { get; }

    /// <summary>Gets the camera's zoom and light.</summary>
    public CameraSwitchesViewModel Switches { get; }

    /// <summary>Gets where the session stands, from the camera's point of view.</summary>
    public ScanState State
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsReady));
                OnPropertyChanged(nameof(IsStarting));
                OnPropertyChanged(nameof(IsScanning));
                OnPropertyChanged(nameof(IsComplete));
                OnPropertyChanged(nameof(ShowIntroduction));
                OnPropertyChanged(nameof(CanStartCheck));
                OnPropertyChanged(nameof(CanSave));
                NotifyCommands();
            }
        }
    }

    /// <summary>
    /// Gets what the session is for. The button that turns the camera on for an empty session decides it; resuming
    /// a session that holds codes keeps it.
    /// </summary>
    public SessionPurpose Purpose
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(IsChecking));
                OnPropertyChanged(nameof(ProgressTitle));
                OnPropertyChanged(nameof(CanSave));
                NotifyCommands();
            }
        }
    }

    /// <summary>Gets a value indicating whether the session checks a printout rather than recovering the file.</summary>
    public bool IsChecking => Purpose is SessionPurpose.Check;

    /// <summary>
    /// Gets the progress card's heading, which says when the session is a check — so nobody finishes a scan
    /// expecting a save button a check never shows.
    /// </summary>
    public string ProgressTitle => IsChecking ? Strings.CheckProgressHeader : Strings.ProgressHeader;

    /// <summary>
    /// Gets a value indicating whether a check can be started: the camera is off and the session is still empty, so
    /// what it is for has not been settled by a code yet.
    /// </summary>
    public bool CanStartCheck => State is ScanState.Ready && !Progress.HasAnyCode;

    /// <summary>Gets a value indicating whether every code is in and the file can be saved — never for a check.</summary>
    public bool CanSave => State is ScanState.Complete && Purpose is SessionPurpose.Recover;

    /// <summary>Gets whether the checked printout is sound, or <see langword="null"/> until a check is over.</summary>
    public StatusMessage? CheckVerdict
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasCheckVerdict));
            }
        }
    }

    /// <summary>Gets a value indicating whether a check is over and its verdict is there to read.</summary>
    public bool HasCheckVerdict => CheckVerdict is not null;

    /// <summary>Gets a value indicating whether the camera is off and more codes can be scanned.</summary>
    public bool IsReady => State is ScanState.Ready;

    /// <summary>Gets a value indicating whether the camera is being started.</summary>
    public bool IsStarting => State is ScanState.Starting;

    /// <summary>Gets a value indicating whether the camera is running.</summary>
    public bool IsScanning => State is ScanState.Scanning;

    /// <summary>Gets a value indicating whether every code is in.</summary>
    public bool IsComplete => State is ScanState.Complete;

    /// <summary>Gets a value indicating whether the introduction is worth showing: nothing has happened yet.</summary>
    public bool ShowIntroduction => !Progress.HasAnyCode && State is ScanState.Ready;

    /// <summary>Gets a value indicating whether a save is under way.</summary>
    public bool IsBusy
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                NotifyCommands();
            }
        }
    }

    /// <summary>Gets why the camera is not running when it was asked to, or <see langword="null"/>.</summary>
    public string? CameraProblem
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasCameraProblem));
            }
        }
    }

    /// <summary>Gets a value indicating whether there is a camera problem to explain.</summary>
    public bool HasCameraProblem => CameraProblem is not null;

    /// <summary>Gets what became of the last new code the camera read, or <see langword="null"/>.</summary>
    public StatusMessage? LastScan
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasLastScan));
            }
        }
    }

    /// <summary>Gets a value indicating whether a code has been read in this session.</summary>
    public bool HasLastScan => LastScan is not null;

    /// <summary>Gets the label of the button that turns the camera on.</summary>
    public string StartLabel => Progress.HasAnyCode ? Strings.ResumeScanning : Strings.StartScanning;

    /// <summary>Gets whether the metadata code — the one that names the file — is in.</summary>
    public string MetadataText => Progress.HasMetadata ? Strings.MetadataReceived : Strings.MetadataMissing;

    /// <summary>
    /// Gets the command that turns the camera on — for a recovery when the session is empty, or to carry on with
    /// whatever the session was started as.
    /// </summary>
    public AsyncRelayCommand StartScanningCommand { get; }

    /// <summary>Gets the command that turns the camera on to check a printout rather than recover the file.</summary>
    public AsyncRelayCommand StartCheckCommand { get; }

    /// <summary>Gets the command that pauses the camera, keeping every code read so far.</summary>
    public RelayCommand StopScanningCommand { get; }

    /// <summary>Gets the command that rebuilds the file and, when it verifies, saves it.</summary>
    public AsyncRelayCommand SaveCommand { get; }

    /// <summary>Gets the command that writes a rebuilt file whose hash did not match, once confirmed.</summary>
    public AsyncRelayCommand SaveAnywayCommand { get; }

    /// <summary>
    /// Gets the command that rebuilds the file in memory, checks its SHA-256 and reports the verdict, keeping none
    /// of the bytes. It runs by itself when a check's last code arrives; it is a command rather than a detached
    /// task so the work is tracked, awaitable, and fails the way every other command does.
    /// </summary>
    public AsyncRelayCommand VerifyCommand { get; }

    /// <summary>Gets the command that discards the session and starts scanning a new one.</summary>
    public AsyncRelayCommand NewSessionCommand { get; }

    private Task OnStartScanningAsync(CancellationToken cancellationToken)
    {
        // An empty session has not committed to anything, so this button makes it a recovery. A session that holds
        // codes carries on as whatever it was started as — Resume scanning resumes a check too.
        if (!Progress.HasAnyCode)
        {
            Purpose = SessionPurpose.Recover;
        }

        return StartCameraAsync(cancellationToken);
    }

    private Task OnStartCheckAsync(CancellationToken cancellationToken)
    {
        Purpose = SessionPurpose.Check;

        return StartCameraAsync(cancellationToken);
    }

    private async Task StartCameraAsync(CancellationToken cancellationToken)
    {
        CameraProblem = null;
        State = ScanState.Starting;

        CameraStartResult result;
        try
        {
            result = await _scanner.StartAsync(cancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Called off rather than failed: there is nothing to explain, and the button is back.
            State = ScanState.Ready;
            return;
        }
        catch (Exception ex)
        {
            // Every type, on purpose: this is the last frame that can still offer a way on. What a device's camera
            // stack throws is open-ended, no button works while the camera is starting, and the codes read so far
            // exist nowhere but in this process.
            _logger.LogError(ex, "Starting the camera failed.");
            result = CameraStartResult.Unavailable;
        }

        switch (result)
        {
            case CameraStartResult.Started:
                Switches.Offer();
                State = ScanState.Scanning;
                break;
            case CameraStartResult.PermissionDenied:
                CameraProblem = Strings.CameraPermissionDenied;
                State = ScanState.Ready;
                break;
            default:
                CameraProblem = Strings.CameraUnavailable;
                State = ScanState.Ready;
                break;
        }
    }

    private void OnStopScanning()
    {
        StopCamera();
        State = ScanState.Ready;
    }

    private void StopCamera()
    {
        Switches.Withdraw();
        _scanner.Stop();

        // After a pause, a code that was refused is worth saying so again: the user may be holding up what they think is
        // another page. An accepted one stays known.
        _seen.ExceptWith(_refused);
        _refused.Clear();
    }

    /// <summary>
    /// Puts the page back to where the camera can be started again. The codes read so far exist nowhere else, and stay.
    /// </summary>
    private void OnCameraLost(object? sender, EventArgs e)
    {
        if (State is not ScanState.Scanning)
        {
            return;
        }

        StopCamera();
        CameraProblem = Strings.CameraLost;
        State = ScanState.Ready;
    }

    private void OnCodesScanned(object? sender, CodesScannedEventArgs e)
    {
        // A frame read just before the camera stopped can still be on its way.
        if (State is not ScanState.Scanning)
        {
            return;
        }

        bool anyNew = false;
        foreach (string code in e.Codes)
        {
            string digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(code)));
            if (!_seen.Add(digest))
            {
                continue;
            }

            anyNew = true;
            AddCodeResult result = Progress.AddCode(code);
            if (result.Outcome is not (AddCodeOutcome.Accepted or AddCodeOutcome.Duplicate))
            {
                _refused.Add(digest);
            }

            Report(result);
        }

        if (!anyNew)
        {
            return;
        }

        Progress.Refresh();

        if (Progress.IsComplete)
        {
            StopCamera();
            State = ScanState.Complete;

            if (IsChecking)
            {
                // The verdict is the announcement: an "every code is in" banner would only be covered by it.
                VerifyCommand.Execute(null);
            }
            else
            {
                _interaction.Publish(StatusMessage.Success(Strings.SessionComplete));
            }
        }
    }

    /// <summary>
    /// Tells the user what became of one new code: on the page, in the hand, and — for a refusal — in a banner.
    /// </summary>
    private void Report(AddCodeResult result)
    {
        if (result.Outcome is AddCodeOutcome.WrongBackup)
        {
            // The message names the backup this session is about, and the code that settled that can be of this very
            // frame. Only then: a snapshot walks the session.
            Progress.Refresh();
        }

        StatusMessage message = OutcomeMessages.Describe(result, Progress.BackupId);
        LastScan = message;

        switch (result.Outcome)
        {
            case AddCodeOutcome.Accepted:
                _haptics.Accepted();
                break;
            case AddCodeOutcome.Duplicate:
                // The same code under a different spelling: nothing changed and nothing is wrong.
                break;
            default:
                _haptics.Rejected();
                _interaction.Publish(message);
                break;
        }
    }

    private async Task OnSaveAsync()
    {
        IsBusy = true;
        AssemblyResult result;
        try
        {
            result = await Progress.AssembleAsync();
        }
        finally
        {
            IsBusy = false;
        }

        if (result.HashVerified)
        {
            await SaveAsync(result);
            return;
        }

        if (result.Outcome is AssemblyOutcome.HashMismatch)
        {
            Progress.HoldUnverified(result);
        }

        _interaction.Publish(OutcomeMessages.Describe(result));
    }

    private async Task OnVerifyAsync()
    {
        IsBusy = true;
        AssemblyResult result;
        try
        {
            result = await Progress.AssembleAsync();
        }
        finally
        {
            IsBusy = false;
        }

        // Only the verdict is kept. The rebuilt bytes go out of scope with the result — a check never holds them
        // for a later save, which is what keeps it from ever producing the file.
        StatusMessage verdict = OutcomeMessages.DescribeCheck(result);
        CheckVerdict = verdict;
        _interaction.Publish(verdict);
    }

    private async Task OnSaveAnywayAsync()
    {
        if (Progress.Unverified is { } unverified && await SaveAsync(unverified))
        {
            // Decided and acted on; leaving the button would only invite a second copy of the same bytes.
            Progress.DiscardUnverified();
        }
    }

    private async Task<bool> SaveAsync(AssemblyResult result)
    {
        RecoveredFileSave save = await _writer.SaveAsync(result, RunBusyAsync);
        if (save.Message is not null)
        {
            _interaction.Publish(save.Message);
        }

        return save.IsSaved;
    }

    private async Task RunBusyAsync(Func<Task> work)
    {
        IsBusy = true;
        try
        {
            await work();
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task OnNewSessionAsync(CancellationToken cancellationToken)
    {
        // Only a session that holds something is worth guarding: confirming the loss of nothing is noise.
        if (Progress.HasAnyCode && !await _interaction.ConfirmDiscardAsync(cancellationToken))
        {
            return;
        }

        StopCamera();
        _seen.Clear();
        CheckVerdict = null;
        LastScan = null;
        CameraProblem = null;
        State = ScanState.Ready;
        Progress.Reset();

        // A new session is for scanning, and for the same purpose as the last — checking a stack of printouts one
        // after the other is the natural follow-up to a check. The camera comes straight back on.
        await StartCameraAsync(cancellationToken);
    }

    private void OnProgressChanged(object? sender, PropertyChangedEventArgs e)
    {
        switch (e.PropertyName)
        {
            case nameof(RecoveryProgress.HasAnyCode):
                OnPropertyChanged(nameof(ShowIntroduction));
                OnPropertyChanged(nameof(CanStartCheck));
                OnPropertyChanged(nameof(StartLabel));
                StartCheckCommand.NotifyCanExecuteChanged();
                break;
            case nameof(RecoveryProgress.HasMetadata):
                OnPropertyChanged(nameof(MetadataText));
                break;
            case nameof(RecoveryProgress.HasUnverified):
                SaveAnywayCommand.NotifyCanExecuteChanged();
                break;
        }
    }

    private void NotifyCommands()
    {
        StartScanningCommand.NotifyCanExecuteChanged();
        StartCheckCommand.NotifyCanExecuteChanged();
        StopScanningCommand.NotifyCanExecuteChanged();
        SaveCommand.NotifyCanExecuteChanged();
        SaveAnywayCommand.NotifyCanExecuteChanged();
        VerifyCommand.NotifyCanExecuteChanged();
        NewSessionCommand.NotifyCanExecuteChanged();
    }
}
