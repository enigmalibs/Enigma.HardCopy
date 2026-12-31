using System.Globalization;
using System.Resources;

namespace Enigma.HardCopy.UI.Resources;

/// <summary>
/// The user-facing strings both applications show with the same words, read from <c>UiStrings.resx</c>.
/// </summary>
/// <remarks>
/// The counterpart of each application's own <c>Strings</c>, and under the same contract: every property name
/// <b>is</b> its resource key, <see cref="Get"/> throws when a key is absent, and names ending in <c>Format</c> are
/// composite format strings whose arguments are documented in the <c>.resx</c>. The class is not called
/// <c>Strings</c> too because a file that shows both kinds would then have to qualify every use.
/// </remarks>
public static class UiStrings
{
    private const string ResourceBaseName = "Enigma.HardCopy.UI.Resources.UiStrings";

    private static readonly ResourceManager _resources = new(ResourceBaseName, typeof(UiStrings).Assembly);

    // ===== Notifications =====

    /// <summary>The info bar's title for a plain informational outcome.</summary>
    public static string NotificationInformationTitle => Get(nameof(NotificationInformationTitle));

    /// <summary>The info bar's title for an outcome that worked.</summary>
    public static string NotificationSuccessTitle => Get(nameof(NotificationSuccessTitle));

    /// <summary>The info bar's title for an outcome the user has to look at.</summary>
    public static string NotificationWarningTitle => Get(nameof(NotificationWarningTitle));

    /// <summary>The info bar's title for a failure.</summary>
    public static string NotificationErrorTitle => Get(nameof(NotificationErrorTitle));

    // ===== Confirmations =====

    /// <summary>The title of the dialog guarding a save of unverified bytes.</summary>
    public static string ConfirmUnverifiedSaveTitle => Get(nameof(ConfirmUnverifiedSaveTitle));

    /// <summary>The prose explaining what unverified bytes are.</summary>
    public static string ConfirmUnverifiedSaveBody => Get(nameof(ConfirmUnverifiedSaveBody));

    /// <summary>The label of the hash the backup recorded.</summary>
    public static string ConfirmUnverifiedSaveExpectedLabel => Get(nameof(ConfirmUnverifiedSaveExpectedLabel));

    /// <summary>The label of the hash the rebuilt bytes actually have.</summary>
    public static string ConfirmUnverifiedSaveActualLabel => Get(nameof(ConfirmUnverifiedSaveActualLabel));

    /// <summary>The label of the button that goes ahead with an unverified save.</summary>
    public static string ConfirmUnverifiedSaveConfirm => Get(nameof(ConfirmUnverifiedSaveConfirm));

    /// <summary>The label of the button that abandons an unverified save.</summary>
    public static string ConfirmUnverifiedSaveCancel => Get(nameof(ConfirmUnverifiedSaveCancel));

    // ===== Recovery progress =====

    /// <summary>The missing codes when they are too many to list.</summary>
    public static string MissingOverflowFormat => Get(nameof(MissingOverflowFormat));

    /// <summary>The size the backup recorded.</summary>
    public static string FileSizeFormat => Get(nameof(FileSizeFormat));

    // ===== Failures =====

    /// <summary>The reason of a failure: the system refused the access.</summary>
    public static string FailureAccessDenied => Get(nameof(FailureAccessDenied));

    /// <summary>The reason of a failure: the disk is full.</summary>
    public static string FailureDiskFull => Get(nameof(FailureDiskFull));

    /// <summary>The reason of a failure: the file is gone.</summary>
    public static string FailureNotFound => Get(nameof(FailureNotFound));

    /// <summary>The reason of a failure: another program has the file open.</summary>
    public static string FailureInUse => Get(nameof(FailureInUse));

    /// <summary>The reason when a saved file, read back, does not hold what was written.</summary>
    public static string FailureNotWhole => Get(nameof(FailureNotWhole));

    /// <summary>The reason when a saved file cannot be read back.</summary>
    public static string FailureNotChecked => Get(nameof(FailureNotChecked));

    /// <summary>The reason of a failure that is none of the others.</summary>
    public static string FailureUnknown => Get(nameof(FailureUnknown));

    private static string Get(string key)
        => _resources.GetString(key, CultureInfo.CurrentUICulture)
           ?? throw new MissingManifestResourceException($"The string '{key}' is missing from UiStrings.resx.");
}
