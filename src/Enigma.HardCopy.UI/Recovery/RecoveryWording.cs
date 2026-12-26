namespace Enigma.HardCopy.UI.Recovery;

/// <summary>
/// The words one application describes a recovery in, for the parts of it both applications share.
/// </summary>
/// <remarks>
/// The rules are the same on both; the words are not, because a phone has less room and shows some of them without the
/// label the desktop puts beside them. Texts that are the same word for word are in
/// <see cref="Resources.UiStrings"/> instead.
/// </remarks>
public sealed record RecoveryWording
{
    /// <summary>Gets how many codes are in: <c>{0}</c> received, <c>{1}</c> in all.</summary>
    public required string CodesFormat { get; init; }

    /// <summary>Gets what stands there before the first code is read.</summary>
    public required string CodesUnknown { get; init; }

    /// <summary>Gets what the missing codes read as before the first code is read.</summary>
    public required string MissingUnknown { get; init; }

    /// <summary>Gets what the missing codes read as when there are none.</summary>
    public required string MissingNone { get; init; }

    /// <summary>Gets the name offered for a file whose backup recorded none.</summary>
    public required string DefaultFileName { get; init; }

    /// <summary>Gets what is said after a verified file was written: <c>{0}</c> is its name.</summary>
    public required string SavedFormat { get; init; }

    /// <summary>Gets what is said after an unverified file was written: <c>{0}</c> is its name.</summary>
    public required string SavedUnverifiedFormat { get; init; }

    /// <summary>Gets what is said when the file could not be written: <c>{0}</c> is the reason.</summary>
    public required string SaveFailedFormat { get; init; }
}
