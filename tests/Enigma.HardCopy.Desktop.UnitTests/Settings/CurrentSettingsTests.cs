using System;
using System.Collections.Generic;
using Enigma.HardCopy.Desktop.Settings;
using Enigma.HardCopy.Desktop.UnitTests.TestDoubles;
using Xunit;

namespace Enigma.HardCopy.Desktop.UnitTests.Settings;

/// <summary>
/// The settings in use: read once, and written at each change with everything the change is not about.
/// </summary>
public sealed class CurrentSettingsTests
{
    [Fact]
    public void Value_IsWhatIsStored_ReadOnce()
    {
        FakeAppSettingsStore store = new(new AppSettings { Theme = AppTheme.Dark });

        CurrentSettings settings = new(store);

        Assert.Equal(AppTheme.Dark, settings.Value.Theme);
        Assert.Same(settings.Value, settings.Value);
        Assert.Equal(1, store.Loads);
        Assert.Empty(store.Saved);
    }

    [Fact]
    public void Change_StoresIt_AndKeepsTheOtherSettings()
    {
        FakeAppSettingsStore store = new(new AppSettings { Theme = AppTheme.Dark });
        CurrentSettings settings = new(store);

        settings.Change(value => value with { Shell = value.Shell with { ShowTitle = false } });
        settings.Change(value => value with { Theme = AppTheme.Light });

        Assert.Equal(new AppSettings { Theme = AppTheme.Light, Shell = new ShellSettings { ShowTitle = false } }, settings.Value);
        Assert.Equal(2, store.Saved.Count);
        Assert.Equal(settings.Value, store.Saved[1]);
    }

    [Fact]
    public void Change_IsRaisedOnce_AndOnlyForADifference()
    {
        FakeAppSettingsStore store = new();
        CurrentSettings settings = new(store);
        List<string?> changed = [];
        settings.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        settings.Change(value => value with { Shell = new ShellSettings() });
        Assert.Empty(changed);
        Assert.Empty(store.Saved);

        settings.Change(value => value with { Theme = AppTheme.Dark });
        Assert.Equal([nameof(CurrentSettings.Value)], changed);
    }

    [Fact]
    public void MissingArguments_AreRejected()
    {
        Assert.Throws<ArgumentNullException>(() => new CurrentSettings(null!));
        Assert.Throws<ArgumentNullException>(() => new CurrentSettings(new FakeAppSettingsStore()).Change(null!));
    }
}
