namespace Enigma.HardCopy.UI.Services;

/// <summary>
/// How one application words the question asked before the codes read so far are thrown away.
/// </summary>
/// <remarks>
/// The guard is the same in both applications and the words are not: the desktop one discards a recovery and its
/// activity log, the phone a session. Each registers its own.
/// </remarks>
public sealed record DiscardQuestion
{
    /// <summary>Gets the question itself.</summary>
    public required string Title { get; init; }

    /// <summary>Gets the prose saying what is thrown away, and what is not.</summary>
    public required string Body { get; init; }

    /// <summary>Gets the label of the button that discards.</summary>
    public required string ConfirmText { get; init; }

    /// <summary>Gets the label of the button that keeps everything.</summary>
    public required string CancelText { get; init; }
}
