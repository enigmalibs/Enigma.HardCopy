using Avalonia.Media;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;

namespace Enigma.HardCopy.UI.Resources;

/// <summary>
/// The Phosphor outlines of the questions both applications ask, resolved once: <c>ToGeometry()</c> re-parses the
/// path data and hands back a fresh, mutable <see cref="Geometry"/> on every call.
/// </summary>
internal static class DialogIcons
{
    /// <summary>The dialog that asks before the codes read so far are thrown away.</summary>
    internal static Geometry Discard { get; } = Resolve(PhosphorIcon.WarningCircle);

    /// <summary>The dialog that asks before bytes which failed their hash check are written.</summary>
    internal static Geometry UnverifiedSave { get; } = Resolve(PhosphorIcon.ShieldWarning);

    private static Geometry Resolve(PhosphorIcon icon) =>
        PhosphorIconSet.Instance.GetGlyph(icon, PhosphorWeight.Regular).ToGeometry();
}
