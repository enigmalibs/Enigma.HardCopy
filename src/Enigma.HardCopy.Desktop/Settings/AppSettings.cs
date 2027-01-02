using System.Text.Json.Serialization;

namespace Enigma.HardCopy.Desktop.Settings;

/// <summary>
/// Everything the application remembers between runs.
/// </summary>
/// <remarks>
/// <para>
/// This is a preference file, not a document: a fresh instance is exactly what a first run should behave like,
/// so every property carries the default the application would have used had the file never existed.
/// </para>
/// <para>
/// <see cref="FormatVersion"/> is written on every save and checked on every load. It is what lets a later
/// version change this shape without a newer file silently mis-reading in an older build — the older build
/// sees a number it does not know and falls back to its defaults rather than guessing. A new key does not need a new
/// number: an older build ignores it, and a file without it has the default.
/// </para>
/// </remarks>
public sealed record AppSettings
{
    /// <summary>The shape of the file this version writes, and the only one it reads.</summary>
    public const int CurrentFormatVersion = 1;

    /// <summary>Gets the shape of the file these settings came from.</summary>
    public int FormatVersion { get; init; } = CurrentFormatVersion;

    /// <summary>Gets the colour variant the user chose.</summary>
    /// <remarks>
    /// Written as its name rather than its number, so the file stays readable — and correctable — by hand.
    /// </remarks>
    [JsonConverter(typeof(JsonStringEnumConverter<AppTheme>))]
    public AppTheme Theme { get; init; } = AppTheme.System;

    /// <summary>Gets what the window has around the page.</summary>
    /// <remarks>A file that says <c>null</c> here has the defaults, like one that says nothing.</remarks>
    public ShellSettings Shell { get; init => field = value ?? new ShellSettings(); } = new();
}
