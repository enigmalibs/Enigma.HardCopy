using Enigma.HardCopy.UI.Recovery;

namespace Enigma.HardCopy.Recover.Resources;

/// <summary>This application's words for the parts of a recovery it shares with the desktop application.</summary>
internal static class RecoveryTexts
{
    internal static RecoveryWording Wording => new()
    {
        CodesFormat = Strings.CodesProgressFormat,
        CodesUnknown = Strings.CodesProgressUnknown,

        // The page leaves the whole section out unless something is missing.
        MissingUnknown = string.Empty,
        MissingNone = string.Empty,
        DefaultFileName = Strings.DefaultFileName,
        SavedFormat = Strings.SavedFormat,
        SavedUnverifiedFormat = Strings.SavedUnverifiedFormat,
        SaveFailedFormat = Strings.SaveFailedFormat,
    };
}
