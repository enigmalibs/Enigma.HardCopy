using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Enigma.HardCopy.Desktop.Diagnostics;
using Enigma.HardCopy.Desktop.Resources;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.Desktop.Settings;

namespace Enigma.HardCopy.Desktop.ViewModels;

/// <summary>
/// The settings page: the appearance of the application, what the window has around the page, and the way to the About
/// dialog. The buttons of the title bar for the theme and for that dialog are this ViewModel's too.
/// </summary>
/// <remarks>
/// <para>
/// The barcode density is not here. It is chosen per run, on the backup page, because the page layout is
/// tuned around the default and a density remembered from a month ago would silently change how many pages
/// the next backup takes.
/// </para>
/// <para>
/// Choosing a variant does two things, in this order and exactly once each: it repaints the application
/// through <see cref="IThemeService"/>, and it writes the choice through <see cref="CurrentSettings"/>. The
/// stored choice is read once here, into the backing field rather than through the property, because
/// <c>App</c> has already applied it before the window was shown — going through the setter would repaint
/// what is already painted and rewrite the file at every start.
/// </para>
/// <para>
/// The title bar's button makes the same choice by the same property, so the selector on the page and the button are
/// never of two minds.
/// </para>
/// </remarks>
public sealed class SettingsViewModel : ObservableObject
{
    private readonly IThemeService _theme;
    private readonly CurrentSettings _settings;
    private readonly IAboutDialogService _about;

    /// <summary>Initializes a new instance of the <see cref="SettingsViewModel"/> class.</summary>
    /// <param name="theme">Repaints the application when the choice changes.</param>
    /// <param name="settings">The settings in use, which keeps the choice between runs.</param>
    /// <param name="about">Shows the About dialog from the about row.</param>
    /// <exception cref="ArgumentNullException">Any argument is <see langword="null"/>.</exception>
    public SettingsViewModel(IThemeService theme, CurrentSettings settings, IAboutDialogService about)
    {
        ArgumentNullException.ThrowIfNull(theme);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(about);

        _theme = theme;
        _settings = settings;
        _about = about;

        Shell = new ShellSettingsViewModel(settings);
        OpenAboutCommand = new AsyncRelayCommand(_about.ShowAsync);
        SwitchThemeCommand = new RelayCommand(OnSwitchTheme);

        // A page that throws while being built is a blank window, so a stored value outside the enum falls
        // back here as well — the store already guards its own file, this guards the contract.
        AppTheme stored = settings.Value.Theme;
        SelectedTheme = Enum.IsDefined(stored) ? ThemeOption.For(stored) : ThemeOption.Default;

        // Last: what was stored is already applied, and only a choice made from here on is worth a repaint and a write.
        PropertyChanged += OnThemeChosen;
        _theme.Changed += OnThemeOnScreenChanged;
    }

    /// <summary>Gets what the window has around the page.</summary>
    public ShellSettingsViewModel Shell { get; }

    /// <summary>Gets the about row's description: the product's name and the version of the running build.</summary>
    public string AboutNote { get; } = string.Format(
        CultureInfo.CurrentCulture,
        Strings.SettingsAboutNoteFormat,
        ProductInformation.DisplayName,
        ProductInformation.Version);

    /// <summary>Gets the command that opens the About dialog.</summary>
    public AsyncRelayCommand OpenAboutCommand { get; }

    /// <summary>
    /// Gets the command that chooses the light variant while the dark one is on screen, and the other way round. Following
    /// the system ends with it, and is chosen again on the page.
    /// </summary>
    public RelayCommand SwitchThemeCommand { get; }

    /// <summary>Gets a value indicating whether the dark variant is on screen, chosen or the system's.</summary>
    public bool IsDarkTheme => _theme.IsDark;

    /// <summary>Gets what <see cref="SwitchThemeCommand"/> does now, in words.</summary>
    public string SwitchThemeText => IsDarkTheme ? Strings.TitleBarLightTheme : Strings.TitleBarDarkTheme;

    /// <summary>Gets the variants on offer.</summary>
    public IReadOnlyList<ThemeOption> Themes => ThemeOption.All;

    /// <summary>Gets or sets the variant the application is painted in.</summary>
    public ThemeOption SelectedTheme
    {
        get;
        set
        {
            // A selector can hand back null while its items are being replaced. That is not a choice.
            if (value is not null)
            {
                SetProperty(ref field, value);
            }
        }
    }

    private void OnSwitchTheme() => SelectedTheme = ThemeOption.For(IsDarkTheme ? AppTheme.Light : AppTheme.Dark);

    private void OnThemeOnScreenChanged(object? sender, EventArgs e)
    {
        OnPropertyChanged(nameof(IsDarkTheme));
        OnPropertyChanged(nameof(SwitchThemeText));
    }

    private void OnThemeChosen(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(SelectedTheme))
        {
            return;
        }

        _theme.Apply(SelectedTheme.Theme);
        _settings.Change(settings => settings with { Theme = SelectedTheme.Theme });
    }
}
