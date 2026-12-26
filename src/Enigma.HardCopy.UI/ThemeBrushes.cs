using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Enigma.HardCopy.UI;

/// <summary>
/// Reaches the control library's theme brushes from code, for the dialogs that are built there rather than in XAML.
/// </summary>
public static class ThemeBrushes
{
    /// <summary>The key of the brush a question or an error carries its icon in.</summary>
    public const string Warning = "EnigmaWarningBrush";

    /// <summary>
    /// Resolves one of the theme's brushes by key. The brush instance is shared and its colour follows the active
    /// variant on its own.
    /// </summary>
    /// <param name="key">The resource key.</param>
    /// <returns>The brush, or <see langword="null"/> when the theme is not loaded — the icon then inherits.</returns>
    public static IBrush? Find(string key)
        => Application.Current is { } application && application.TryFindResource(key, out object? value)
            ? value as IBrush
            : null;
}
