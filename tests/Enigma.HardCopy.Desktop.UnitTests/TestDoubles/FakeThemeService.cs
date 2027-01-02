using System;
using System.Collections.Generic;
using System.Linq;
using Enigma.HardCopy.Desktop.Services;
using Enigma.HardCopy.Desktop.Settings;

namespace Enigma.HardCopy.Desktop.UnitTests.TestDoubles;

/// <summary>
/// Stands in for the application's repainting, keeping every variant it was asked for so a test can assert
/// both how many times it was asked and what it was asked for.
/// </summary>
internal sealed class FakeThemeService : IThemeService
{
    private readonly List<AppTheme> _applied = [];

    /// <summary>Gets every variant applied, in order.</summary>
    internal IReadOnlyList<AppTheme> Applied => _applied;

    /// <inheritdoc/>
    public event EventHandler? Changed;

    /// <summary>Gets or sets a value indicating whether the operating system is dark, for the variant that follows it.</summary>
    internal bool SystemIsDark
    {
        get;
        set
        {
            field = value;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <inheritdoc/>
    public bool IsDark => _applied.LastOrDefault() switch
    {
        AppTheme.Light => false,
        AppTheme.Dark => true,
        _ => SystemIsDark,
    };

    /// <inheritdoc/>
    public void Apply(AppTheme theme)
    {
        _applied.Add(theme);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
