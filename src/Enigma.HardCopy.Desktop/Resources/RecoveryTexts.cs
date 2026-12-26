using Enigma.HardCopy.UI.Recovery;

namespace Enigma.HardCopy.Desktop.Resources;

/// <summary>This application's words for the parts of a recovery it shares with the recovery app.</summary>
internal static class RecoveryTexts
{
    internal static RecoveryWording Wording => new()
    {
        CodesFormat = Strings.RecoverChunksFormat,
        CodesUnknown = Strings.RecoverChunksUnknown,
        MissingUnknown = Strings.RecoverMissingNothingKnown,
        MissingNone = Strings.RecoverMissingNone,
        DefaultFileName = Strings.RecoverDefaultFileName,
        SavedFormat = Strings.RecoverSavedFormat,
        SavedUnverifiedFormat = Strings.RecoverSavedUnverifiedFormat,
        SaveFailedFormat = Strings.RecoverWriteFailedFormat,
    };
}
