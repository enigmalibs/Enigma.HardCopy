using System;
using System.Text.Json.Serialization;

namespace Enigma.HardCopy.Desktop.Settings;

/// <summary>
/// What the window has around the page, and where. Every default is what a first run looks like.
/// </summary>
/// <remarks>
/// The sides and the displays are this application's own names, not the control library's: what is in a user's file must
/// not change with a package.
/// </remarks>
public sealed record ShellSettings
{
    /// <summary>The roundest corners on offer, in device-independent pixels.</summary>
    public const int MaxCornerRadius = 16;

    /// <summary>Gets a value indicating whether the title bar shows the application's icon.</summary>
    public bool ShowIcon { get; init; } = true;

    /// <summary>Gets a value indicating whether the title bar shows the title.</summary>
    public bool ShowTitle { get; init; } = true;

    /// <summary>Gets a value indicating whether the title bar has the button for the theme.</summary>
    public bool ShowThemeButton { get; init; } = true;

    /// <summary>Gets a value indicating whether the title bar has the button for the About dialog.</summary>
    public bool ShowAboutButton { get; init; } = true;

    /// <summary>Gets a value indicating whether the title bar has the button for the settings.</summary>
    public bool ShowSettingsButton { get; init; } = true;

    /// <summary>Gets the side of the page the navigation bar is on.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<NavigationSide>))]
    public NavigationSide NavigationSide { get; init; } = NavigationSide.Left;

    /// <summary>Gets how the navigation bar draws its entries.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<NavigationDisplay>))]
    public NavigationDisplay NavigationDisplay { get; init; } = NavigationDisplay.SmallIcon;

    /// <summary>
    /// Gets the radius of the window's corners, from 0, which is square, to <see cref="MaxCornerRadius"/>. A number outside
    /// is brought to the nearer end. It is used where the application draws the window's frame, which is on Linux.
    /// </summary>
    public int CornerRadius { get; init => field = Math.Clamp(value, 0, MaxCornerRadius); } = 6;
}
