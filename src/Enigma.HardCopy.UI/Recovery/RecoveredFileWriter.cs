using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.UI.Services;
using Microsoft.Extensions.Logging;

namespace Enigma.HardCopy.UI.Recovery;

/// <summary>
/// Saves a rebuilt file: asks where, writes it, and says what came of it.
/// </summary>
/// <remarks>
/// <b>A hash mismatch never saves silently.</b> Both applications make that promise, so it is kept here and not on their
/// pages: a file that did not verify is written only after an explicit agreement, and the message says what it is. The
/// question comes before the picker, so declining costs nothing.
/// </remarks>
public sealed class RecoveredFileWriter
{
    private readonly IRecoveredFileSaver _saver;
    private readonly IConfirmationService _confirmations;
    private readonly RecoveryWording _wording;
    private readonly ILogger<RecoveredFileWriter> _logger;

    /// <summary>Initializes a new instance of the <see cref="RecoveredFileWriter"/> class.</summary>
    /// <param name="saver">Asks where the file goes.</param>
    /// <param name="confirmations">Asks before unverified bytes are written.</param>
    /// <param name="wording">The application's own words.</param>
    /// <param name="logger">Records failures for diagnosis; the user sees the friendly message instead.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public RecoveredFileWriter(
        IRecoveredFileSaver saver,
        IConfirmationService confirmations,
        RecoveryWording wording,
        ILogger<RecoveredFileWriter> logger)
    {
        ArgumentNullException.ThrowIfNull(saver);
        ArgumentNullException.ThrowIfNull(confirmations);
        ArgumentNullException.ThrowIfNull(wording);
        ArgumentNullException.ThrowIfNull(logger);

        _saver = saver;
        _confirmations = confirmations;
        _wording = wording;
        _logger = logger;
    }

    /// <summary>Saves a rebuilt file.</summary>
    /// <param name="result">The file, verified or not.</param>
    /// <param name="whileWriting">
    /// Runs the write it is given, with whatever the page shows meanwhile around it. Not called when the user backs out.
    /// </param>
    /// <param name="cancellationToken">
    /// A token that ends the asking. The write itself is not cancelled: it is over in a moment, and half a file helps nobody.
    /// </param>
    /// <returns>Whether the file was written, and what to say about it.</returns>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="result"/> holds no file.</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was cancelled.</exception>
    public async Task<RecoveredFileSave> SaveAsync(
        AssemblyResult result,
        Func<Func<Task>, Task> whileWriting,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(whileWriting);
        if (result.Content is not byte[] content)
        {
            throw new ArgumentException("There is no file to save.", nameof(result));
        }

        // Only an explicit agreement gets past here — a dismissed dialog is a refusal.
        if (!result.HashVerified
            && !await _confirmations.ConfirmUnverifiedSaveAsync(
                result.Metadata?.Sha256Hex ?? string.Empty,
                result.Sha256Hex ?? string.Empty,
                cancellationToken))
        {
            return RecoveredFileSave.Dismissed;
        }

        try
        {
            ISaveTarget? target = await _saver.ChooseDestinationAsync(
                RecoveryProgress.SuggestedName(result.Metadata, _wording),
                cancellationToken);

            if (target is null)
            {
                return RecoveredFileSave.Dismissed;
            }

            // No token from here on.
            await whileWriting(() => target.WriteAllBytesAsync(content, CancellationToken.None));

            return new RecoveredFileSave(
                IsSaved: true,
                result.HashVerified
                    ? StatusMessage.Success(Format(_wording.SavedFormat, target.Name))
                    : StatusMessage.Warning(Format(_wording.SavedUnverifiedFormat, target.Name)));
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            // Every type, on purpose: the picker and the file behind it belong to the platform — on a phone, to
            // whichever document provider the user chose — and what those throw is open-ended. The codes are still
            // here, so a save can be retried.
            _logger.LogError(ex, "Saving the recovered file failed.");

            return new RecoveredFileSave(
                IsSaved: false,
                StatusMessage.Error(Format(_wording.SaveFailedFormat, FailureMessages.Describe(ex))));
        }
    }

    private static string Format(string format, params object?[] arguments)
        => string.Format(CultureInfo.CurrentCulture, format, arguments);
}
