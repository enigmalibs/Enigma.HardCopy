using System;
using Avalonia;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.HardCopy.Desktop.Settings;

namespace Enigma.HardCopy.Desktop.ViewModels;

/// <summary>
/// What the window has around the page: each setting as the page offers it, and as the window takes it.
/// </summary>
/// <remarks>
/// Nothing is kept here. Every property reads <see cref="CurrentSettings"/>, and every change goes there, which stores it
/// and says so; the window is bound to this object and follows at once.
/// </remarks>
public sealed class ShellSettingsViewModel : ObservableObject
{
    private readonly CurrentSettings _settings;

    /// <summary>Initializes a new instance of the <see cref="ShellSettingsViewModel"/> class.</summary>
    /// <param name="settings">The settings in use.</param>
    /// <exception cref="ArgumentNullException"><paramref name="settings"/> is <see langword="null"/>.</exception>
    public ShellSettingsViewModel(CurrentSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        _settings = settings;

        // No name: any of them may have changed, and a binding that reads the same value again does nothing.
        _settings.PropertyChanged += (_, _) => OnPropertyChanged(string.Empty);
    }

    /// <summary>Gets or sets a value indicating whether the title bar shows the application's icon.</summary>
    public bool ShowIcon
    {
        get => Shell.ShowIcon;
        set => Change(Shell with { ShowIcon = value });
    }

    /// <summary>Gets or sets a value indicating whether the title bar shows the title.</summary>
    public bool ShowTitle
    {
        get => Shell.ShowTitle;
        set => Change(Shell with { ShowTitle = value });
    }

    /// <summary>Gets or sets a value indicating whether the title bar has the button for the theme.</summary>
    public bool ShowThemeButton
    {
        get => Shell.ShowThemeButton;
        set => Change(Shell with { ShowThemeButton = value });
    }

    /// <summary>Gets or sets a value indicating whether the title bar has the button for the About dialog.</summary>
    public bool ShowAboutButton
    {
        get => Shell.ShowAboutButton;
        set => Change(Shell with { ShowAboutButton = value });
    }

    /// <summary>Gets or sets a value indicating whether the title bar has the button for the settings.</summary>
    public bool ShowSettingsButton
    {
        get => Shell.ShowSettingsButton;
        set => Change(Shell with { ShowSettingsButton = value });
    }

    /// <summary>Gets or sets the side of the page the navigation bar is on.</summary>
    public NavigationSide NavigationSide
    {
        get => Shell.NavigationSide;
        set => Change(Shell with { NavigationSide = value });
    }

    /// <summary>Gets or sets how the navigation bar draws its entries.</summary>
    public NavigationDisplay NavigationDisplay
    {
        get => Shell.NavigationDisplay;
        set => Change(Shell with { NavigationDisplay = value });
    }

    /// <summary>Gets or sets the radius of the window's corners.</summary>
    public int CornerRadius
    {
        get => Shell.CornerRadius;
        set => Change(Shell with { CornerRadius = value });
    }

    /// <summary>Gets <see cref="NavigationSide"/> as the window takes it.</summary>
    public Dock NavigationBarPlacement => NavigationSide switch
    {
        NavigationSide.Right => Dock.Right,
        NavigationSide.Top => Dock.Top,
        NavigationSide.Bottom => Dock.Bottom,
        _ => Dock.Left,
    };

    /// <summary>Gets <see cref="NavigationDisplay"/> as the navigation bar takes it.</summary>
    public NavigationDisplayMode NavigationBarDisplayMode => NavigationDisplay switch
    {
        NavigationDisplay.SmallIconAndTitle => NavigationDisplayMode.SmallIconWithTitleBeside,
        NavigationDisplay.LargeIcon => NavigationDisplayMode.LargeIconWithTooltip,
        NavigationDisplay.LargeIconAndTitle => NavigationDisplayMode.LargeIconWithTitleBelow,
        _ => NavigationDisplayMode.SmallIconWithTooltip,
    };

    /// <summary>Gets <see cref="CornerRadius"/> as the window takes it.</summary>
    public CornerRadius WindowCornerRadius => new(CornerRadius);

    private ShellSettings Shell => _settings.Value.Shell;

    private void Change(ShellSettings shell) => _settings.Change(settings => settings with { Shell = shell });
}
