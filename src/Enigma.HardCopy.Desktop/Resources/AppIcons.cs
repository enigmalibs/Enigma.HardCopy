using Avalonia.Media;
using Enigma.Icons.Avalonia;
using Enigma.Icons.Phosphor;

namespace Enigma.HardCopy.Desktop.Resources;

/// <summary>
/// The Phosphor icon outlines this application resolves from C#.
/// </summary>
/// <remarks>
/// <para>
/// Markup has shorter ways to the same artwork: <c>&lt;ei:Icon Kind="…"/&gt;</c>, and <c>{ei:IconGeometry …}</c> where a
/// control of the library asks for a geometry. This class is for the geometries that have to be chosen in code, such as
/// a navigation item's icon.
/// </para>
/// <para>
/// Each outline is resolved once and kept: <c>ToGeometry()</c> re-parses the path data on every call and
/// hands back a fresh, mutable <see cref="Geometry"/>, so resolving per binding evaluation would be pure
/// waste. One consumer per icon means the shared instance is safe; an icon that needed its own
/// <see cref="Geometry.Transform"/> would have to resolve its own.
/// </para>
/// </remarks>
public static class AppIcons
{
    /// <summary>The backup page, on the navigation rail: what a printed backup looks like.</summary>
    public static Geometry Backup { get; } = Resolve(PhosphorIcon.QrCode);

    /// <summary>The recovery page, on the navigation rail: the backup being turned back into the file.</summary>
    public static Geometry Recover { get; } = Resolve(PhosphorIcon.ArrowsCounterClockwise);

    /// <summary>The settings page, on the navigation rail's footer.</summary>
    public static Geometry Settings { get; } = Resolve(PhosphorIcon.Gear);

    /// <summary>The safety net's dialog: something failed that nothing else handled.</summary>
    public static Geometry UnhandledError { get; } = Resolve(PhosphorIcon.Warning);

    /// <summary>Resolves one Phosphor glyph, at the regular weight, into its outline.</summary>
    /// <param name="icon">The icon to resolve.</param>
    /// <returns>The glyph's outline, ready for any geometry slot.</returns>
    private static Geometry Resolve(PhosphorIcon icon) =>
        PhosphorIconSet.Instance.GetGlyph(icon, PhosphorWeight.Regular).ToGeometry();
}
