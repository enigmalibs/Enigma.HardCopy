using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls.Navigation;
using Enigma.HardCopy.Desktop.Settings;
using Enigma.HardCopy.Desktop.UnitTests.TestDoubles;
using Enigma.HardCopy.Desktop.ViewModels;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests;

/// <summary>
/// What the window has around the page, as the settings page offers it and as the window takes it.
/// </summary>
public sealed class ShellSettingsViewModelTests
{
    private readonly FakeAppSettingsStore _store = new(new AppSettings { Theme = AppTheme.Dark });

    [Theory]
    [InlineData(NavigationSide.Left, Dock.Left)]
    [InlineData(NavigationSide.Right, Dock.Right)]
    [InlineData(NavigationSide.Top, Dock.Top)]
    [InlineData(NavigationSide.Bottom, Dock.Bottom)]
    public void EachSide_IsTheWindowsOwn(NavigationSide side, Dock expected)
        => Assert.Equal(expected, Create(new ShellSettings { NavigationSide = side }).NavigationBarPlacement);

    [Theory]
    [InlineData(NavigationDisplay.SmallIcon, NavigationDisplayMode.SmallIconWithTooltip)]
    [InlineData(NavigationDisplay.SmallIconAndTitle, NavigationDisplayMode.SmallIconWithTitleBeside)]
    [InlineData(NavigationDisplay.LargeIcon, NavigationDisplayMode.LargeIconWithTooltip)]
    [InlineData(NavigationDisplay.LargeIconAndTitle, NavigationDisplayMode.LargeIconWithTitleBelow)]
    public void EachDisplay_IsTheBarsOwn(NavigationDisplay display, NavigationDisplayMode expected)
        => Assert.Equal(expected, Create(new ShellSettings { NavigationDisplay = display }).NavigationBarDisplayMode);

    [Fact]
    public void TheDefaults_AreEverythingInTheTitleBar_SmallIconsOnTheLeft_AndSlightlyRoundCorners()
    {
        ShellSettingsViewModel shell = Create(new ShellSettings());

        Assert.True(shell.ShowIcon && shell.ShowTitle && shell.ShowThemeButton && shell.ShowAboutButton && shell.ShowSettingsButton);
        Assert.Equal(Dock.Left, shell.NavigationBarPlacement);
        Assert.Equal(NavigationDisplayMode.SmallIconWithTooltip, shell.NavigationBarDisplayMode);
        Assert.Equal(new CornerRadius(6), shell.WindowCornerRadius);
    }

    /// <summary>Each property has a setting of its own behind it, and a change stores that one alone.</summary>
    [Fact]
    public void EachChange_IsStored_WithoutTouchingAnyOtherSetting()
    {
        ShellSettingsViewModel shell = Create(new ShellSettings());
        ShellSettings expected = new();

        Check(() => shell.ShowIcon = false, expected = expected with { ShowIcon = false });
        Check(() => shell.ShowTitle = false, expected = expected with { ShowTitle = false });
        Check(() => shell.ShowThemeButton = false, expected = expected with { ShowThemeButton = false });
        Check(() => shell.ShowAboutButton = false, expected = expected with { ShowAboutButton = false });
        Check(() => shell.ShowSettingsButton = false, expected = expected with { ShowSettingsButton = false });
        Check(() => shell.NavigationSide = NavigationSide.Top, expected = expected with { NavigationSide = NavigationSide.Top });
        Check(() => shell.NavigationDisplay = NavigationDisplay.LargeIcon, expected = expected with { NavigationDisplay = NavigationDisplay.LargeIcon });
        Check(() => shell.CornerRadius = 12, expected with { CornerRadius = 12 });

        void Check(Action change, ShellSettings stored)
        {
            int saves = _store.Saved.Count;

            change();

            Assert.Equal(saves + 1, _store.Saved.Count);
            Assert.Equal(new AppSettings { Theme = AppTheme.Dark, Shell = stored }, _store.Saved[^1]);
        }
    }

    [Fact]
    public void AChange_IsRaisedForEveryProperty_SoTheWindowFollows()
    {
        ShellSettingsViewModel shell = Create(new ShellSettings());
        List<string?> changed = [];
        shell.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        shell.NavigationSide = NavigationSide.Right;
        shell.NavigationSide = NavigationSide.Right;

        Assert.Equal([string.Empty], changed);
    }

    /// <summary>A value without an option would leave its selector empty.</summary>
    [Fact]
    public void TheSelectors_OfferEveryValue_StartingWithTheDefault()
    {
        ShellSettingsViewModel shell = Create(new ShellSettings());

        Assert.Equal(Enum.GetValues<NavigationSide>(), shell.NavigationSides.Select(option => option.Value));
        Assert.Equal(Enum.GetValues<NavigationDisplay>(), shell.NavigationDisplays.Select(option => option.Value));
        Assert.Same(shell.NavigationSides[0], shell.SelectedNavigationSide);
        Assert.Same(shell.NavigationDisplays[0], shell.SelectedNavigationDisplay);
        Assert.Equal(shell.NavigationSides[0].Label, shell.NavigationSides[0].ToString());
    }

    [Fact]
    public void AnEmptyControl_IsNotAChoice()
    {
        ShellSettingsViewModel shell = Create(new ShellSettings());

        shell.SelectedNavigationSide = null!;
        shell.SelectedNavigationDisplay = null!;
        shell.CornerRadiusNumber = null;

        Assert.Equal(6, shell.CornerRadiusNumber);
        Assert.Empty(_store.Saved);
    }

    [Fact]
    public void TheCornerRadius_IsOfferedWhereItIsUsed()
        => Assert.Equal(OperatingSystem.IsLinux(), Create(new ShellSettings()).OffersCornerRadius);

    private ShellSettingsViewModel Create(ShellSettings shell)
    {
        _store.Stored = _store.Stored with { Shell = shell };

        return new ShellSettingsViewModel(new CurrentSettings(_store));
    }
}
