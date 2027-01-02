using System;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Enigma.HardCopy.Desktop.Settings;

/// <summary>
/// The settings in use: read once from the store, changed here, and written at each change.
/// </summary>
/// <remarks>
/// The settings are one file, and more than one part of the application changes them. Each changes the value it knows in
/// what is here, so that no part writes the others' values back to their defaults. UI thread only.
/// </remarks>
public sealed class CurrentSettings : ObservableObject
{
    private readonly IAppSettingsStore _store;

    /// <summary>Initializes a new instance of the <see cref="CurrentSettings"/> class with what is stored.</summary>
    /// <param name="store">Holds the settings between runs.</param>
    /// <exception cref="ArgumentNullException"><paramref name="store"/> is <see langword="null"/>.</exception>
    public CurrentSettings(IAppSettingsStore store)
    {
        ArgumentNullException.ThrowIfNull(store);

        _store = store;
        Value = store.Load();
    }

    /// <summary>Gets the settings. Another object after each change.</summary>
    public AppSettings Value { get; private set => SetProperty(ref field, value); }

    /// <summary>Changes the settings and stores them. Without a difference, nothing is written and nothing is raised.</summary>
    /// <param name="change">Makes the new settings from the present ones.</param>
    /// <exception cref="ArgumentNullException"><paramref name="change"/> is <see langword="null"/>.</exception>
    public void Change(Func<AppSettings, AppSettings> change)
    {
        ArgumentNullException.ThrowIfNull(change);

        AppSettings changed = change(Value);
        if (changed == Value)
        {
            return;
        }

        _store.Save(changed);
        Value = changed;
    }
}
