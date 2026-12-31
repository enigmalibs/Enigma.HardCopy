using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.UI.Resources;
using Microsoft.Extensions.Logging;

namespace Enigma.HardCopy.UI.Recovery;

/// <summary>
/// One recovery as a page shows it: how far it has got, what is missing, and whether a rebuilt file is waiting for the
/// user's decision.
/// </summary>
/// <remarks>
/// <para>
/// Both applications' recovery pages own one of these and bind to it. It holds the <see cref="RecoverySession"/>, so
/// the rules about what counts as progress are written once; the pages keep what differs — where codes come from, and
/// what happens around a save.
/// </para>
/// <para>
/// A snapshot, refreshed on request: codes arrive by the dozen, and the page is told once per batch rather than once
/// per code. Everything but <see cref="AddImageAsync"/> and <see cref="AssembleAsync"/> is for the UI thread, and those
/// two come back to it.
/// </para>
/// </remarks>
public sealed class RecoveryProgress : ObservableObject
{
    /// <summary>How many runs of missing indexes are listed before the rest is summarised as a count.</summary>
    public const int MaxListedMissingRanges = 8;

    private readonly RecoveryWording _wording;
    private readonly ILogger<RecoveryProgress> _logger;

    private RecoverySession _session = new();
    private RecoveryStatus _status;

    /// <summary>Initializes a new instance of the <see cref="RecoveryProgress"/> class.</summary>
    /// <param name="wording">The application's own words.</param>
    /// <param name="logger">Records each file that is rebuilt: counts and the verdict, never a name, a hash or a code.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public RecoveryProgress(RecoveryWording wording, ILogger<RecoveryProgress> logger)
    {
        ArgumentNullException.ThrowIfNull(wording);
        ArgumentNullException.ThrowIfNull(logger);

        _wording = wording;
        _logger = logger;
        _status = _session.Status;
    }

    /// <summary>Gets a value indicating whether any code has been accepted yet.</summary>
    public bool HasAnyCode => _status.BackupId is not null;

    /// <summary>Gets the backup being recovered, or <see langword="null"/> while it is unknown.</summary>
    public string? BackupId => _status.BackupId;

    /// <summary>Gets a value indicating whether the metadata code has been read.</summary>
    public bool HasMetadata => _status.HasMetadata;

    /// <summary>
    /// Gets the name the file will be suggested under, or <see langword="null"/> until the metadata code is in.
    /// </summary>
    public string? FileName => _status.Metadata is { } metadata ? SuggestedName(metadata, _wording) : null;

    /// <summary>Gets the recorded size, written out, or <see langword="null"/> until the metadata code is in.</summary>
    public string? FileSizeText => _status.Metadata is { } metadata
        ? Format(UiStrings.FileSizeFormat, metadata.OriginalSizeInBytes)
        : null;

    /// <summary>Gets the hash recorded in the backup, or <see langword="null"/> until the metadata code is in.</summary>
    public string? ExpectedSha256 => _status.Metadata?.Sha256Hex;

    /// <summary>
    /// Gets how many data codes the backup is made of, or <see langword="null"/> until the first code is read. It can
    /// change while the codes are few — see <see cref="RecoveryStatus.TotalChunks"/>.
    /// </summary>
    public int? TotalChunks => _status.TotalChunks;

    /// <summary>Gets how many data codes are in, against how many the backup is made of.</summary>
    public string CodesText => _status.TotalChunks is int total
        ? Format(_wording.CodesFormat, _status.ReceivedChunks, total)
        : _wording.CodesUnknown;

    /// <summary>Gets a value indicating whether some data codes are known to be missing.</summary>
    public bool HasMissing => _status.MissingCount > 0;

    /// <summary>Gets the data codes still missing, as ranges, the longest lists summarised.</summary>
    public string MissingText
    {
        get
        {
            if (_status.TotalChunks is null)
            {
                return _wording.MissingUnknown;
            }

            return HasMissing
                ? IndexRanges.Format(_status.MissingIndexes, MaxListedMissingRanges, _status.MissingCount)
                : _wording.MissingNone;
        }
    }

    /// <summary>
    /// Gets how far the recovery has got, from 0 to 100, counting the metadata code as one more code: the file
    /// cannot be rebuilt without it, so a bar at 100 % without it would be a lie.
    /// </summary>
    public double ProgressPercent => _status.TotalChunks is int total
        ? (_status.ReceivedChunks + (_status.HasMetadata ? 1 : 0)) * 100d / (total + 1)
        : 0d;

    /// <summary>Gets a value indicating whether everything needed to rebuild the file is present.</summary>
    public bool IsComplete => _status.IsComplete;

    /// <summary>
    /// Gets the first index two different codes claim, or <see langword="null"/> when there is none. The next one, if
    /// any, follows once <see cref="UseNewCode"/> or <see cref="KeepFirstCode"/> settles it.
    /// </summary>
    public int? ConflictingIndex => _status.ConflictingIndexes.Count > 0 ? _status.ConflictingIndexes[0] : null;

    /// <summary>
    /// Gets the rebuilt file whose hash did not match, while the user has not decided about it, or
    /// <see langword="null"/>. It is set by <see cref="HoldUnverified"/> only, and never without a message that explains
    /// what the bytes are.
    /// </summary>
    public AssemblyResult? Unverified
    {
        get;
        private set
        {
            if (SetProperty(ref field, value))
            {
                OnPropertyChanged(nameof(HasUnverified));
            }
        }
    }

    /// <summary>Gets a value indicating whether a rebuilt but unverified file waits for the user's decision.</summary>
    public bool HasUnverified => Unverified is not null;

    /// <summary>Offers one code to the recovery. <see cref="Refresh"/> shows what came of it.</summary>
    /// <param name="code">The code's text, as read or typed.</param>
    /// <returns>What became of the code.</returns>
    public AddCodeResult AddCode(string? code) => _session.AddCode(code);

    /// <summary>
    /// Reads every code in an image, off the UI thread. <see cref="Refresh"/> shows what came of it.
    /// </summary>
    /// <param name="image">The image's bytes.</param>
    /// <param name="cancellationToken">
    /// A token that keeps the reading from starting. One that has started runs to its end — the barcode reader takes no
    /// token — and its codes count.
    /// </param>
    /// <returns>What was found in the image.</returns>
    /// <exception cref="InputTooLargeException">The picture has too many pixels to be read.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public Task<ImageScanResult> AddImageAsync(byte[] image, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(image);

        RecoverySession session = _session;

        return Task.Run(
            () =>
            {
                using MemoryStream stream = new(image, writable: false);

                return session.AddImage(stream);
            },
            cancellationToken);
    }

    /// <summary>Settles the open conflict with the code that came last.</summary>
    public void UseNewCode()
    {
        if (ConflictingIndex is int index)
        {
            // The verdict on a file does not outlive one of the codes it was rebuilt from.
            DiscardUnverified();
            _session.ReplaceHeld(index);
            Refresh();
        }
    }

    /// <summary>Settles the open conflict with the code that came first.</summary>
    public void KeepFirstCode()
    {
        if (ConflictingIndex is int index)
        {
            _session.KeepHeld(index);
            Refresh();
        }
    }

    /// <summary>
    /// Rebuilds the file and checks its hash, off the UI thread: decompressing and hashing a large backup would freeze
    /// the page.
    /// </summary>
    /// <param name="cancellationToken">
    /// A token that keeps the rebuild from starting. One that has started runs to its end, which is a moment away.
    /// </param>
    /// <returns>The rebuilt file, or why there is none. Nothing of it is kept here.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<AssemblyResult> AssembleAsync(CancellationToken cancellationToken = default)
    {
        AssemblyResult result = await Task.Run(_session.TryAssemble, cancellationToken);

        // A verified file settles whatever conflict was still open.
        Refresh();

        if (result.Content is not null)
        {
            _logger.LogInformation(
                "A file was rebuilt from {CodeCount} codes; its hash matches the recorded one: {Verified}.",
                _status.TotalChunks + 1, // The metadata code is one of them.
                result.HashVerified);
        }

        return result;
    }

    /// <summary>Holds a rebuilt file whose hash did not match until the user decides about it.</summary>
    /// <param name="result">The rebuilt file.</param>
    /// <exception cref="ArgumentNullException"><paramref name="result"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="result"/> is not such a file.</exception>
    public void HoldUnverified(AssemblyResult result)
    {
        ArgumentNullException.ThrowIfNull(result);
        if (result.Outcome is not AssemblyOutcome.HashMismatch)
        {
            throw new ArgumentException("Only a file whose hash did not match waits for a decision.", nameof(result));
        }

        Unverified = result;
    }

    /// <summary>
    /// Forgets the file that waits for a decision, if any: it was decided about, or a new code made the verdict that
    /// produced it obsolete.
    /// </summary>
    public void DiscardUnverified() => Unverified = null;

    /// <summary>Forgets everything and begins a new recovery.</summary>
    public void Reset()
    {
        _session = new RecoverySession();
        DiscardUnverified();
        Refresh();
    }

    /// <summary>Takes a new snapshot of the session and tells the page about it.</summary>
    public void Refresh()
    {
        _status = _session.Status;

        OnPropertyChanged(nameof(HasAnyCode));
        OnPropertyChanged(nameof(BackupId));
        OnPropertyChanged(nameof(HasMetadata));
        OnPropertyChanged(nameof(FileName));
        OnPropertyChanged(nameof(FileSizeText));
        OnPropertyChanged(nameof(ExpectedSha256));
        OnPropertyChanged(nameof(TotalChunks));
        OnPropertyChanged(nameof(CodesText));
        OnPropertyChanged(nameof(HasMissing));
        OnPropertyChanged(nameof(MissingText));
        OnPropertyChanged(nameof(ProgressPercent));
        OnPropertyChanged(nameof(IsComplete));
        OnPropertyChanged(nameof(ConflictingIndex));
    }

    /// <summary>The recorded name, or the application's default when a backup records none that can be used.</summary>
    /// <param name="metadata">What the backup says about the file.</param>
    /// <param name="wording">The application's own words.</param>
    /// <returns>The name.</returns>
    internal static string SuggestedName(BackupMetadata? metadata, RecoveryWording wording)
        => string.IsNullOrWhiteSpace(metadata?.FileName) ? wording.DefaultFileName : metadata.FileName;

    private static string Format(string format, params object?[] arguments)
        => string.Format(CultureInfo.CurrentCulture, format, arguments);
}
