namespace Enigma.HardCopy.UI.Recovery;

/// <summary>What came of saving a recovered file.</summary>
/// <param name="IsSaved">Whether the file was written.</param>
/// <param name="Message">
/// What to tell the user, or <see langword="null"/> when they backed out themselves and nothing needs saying.
/// </param>
public sealed record RecoveredFileSave(bool IsSaved, StatusMessage? Message)
{
    /// <summary>Gets the result of a save the user backed out of.</summary>
    public static RecoveredFileSave Dismissed { get; } = new(IsSaved: false, Message: null);
}
