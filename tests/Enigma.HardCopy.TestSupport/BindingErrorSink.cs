using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Logging;

namespace Enigma.HardCopy.TestSupport;

/// <summary>Keeps what Avalonia logs about bindings that do not work. Used on the UI thread alone.</summary>
internal sealed class BindingErrorSink : ILogSink
{
    private readonly List<string> _errors = [];

    /// <inheritdoc/>
    public bool IsEnabled(LogEventLevel level, string area) => level >= LogEventLevel.Warning && area == LogArea.Binding;

    /// <inheritdoc/>
    public void Log(LogEventLevel level, string area, object? source, string messageTemplate)
        => Log(level, area, source, messageTemplate, []);

    /// <inheritdoc/>
    public void Log(LogEventLevel level, string area, object? source, string messageTemplate, params object?[] propertyValues)
    {
        if (IsEnabled(level, area))
        {
            _errors.Add(string.Create(
                CultureInfo.InvariantCulture,
                $"{source?.GetType().Name}: {messageTemplate} [{string.Join(" | ", propertyValues)}]"));
        }
    }

    /// <summary>Forgets what an earlier test left.</summary>
    internal void Clear() => _errors.Clear();

    /// <summary>Fails when a binding did not work.</summary>
    /// <exception cref="InvalidOperationException">There is at least one.</exception>
    internal void ThrowIfAny()
    {
        if (_errors.Count > 0)
        {
            throw new InvalidOperationException(
                $"Bindings that do not work:{Environment.NewLine}{string.Join(Environment.NewLine, _errors)}");
        }
    }
}
