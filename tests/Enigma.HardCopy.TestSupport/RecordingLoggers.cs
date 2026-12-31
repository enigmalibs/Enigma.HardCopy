using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;

namespace Enigma.HardCopy.TestSupport;

/// <summary>
/// Makes loggers and keeps what each is told together with its category: which class a log line points at.
/// </summary>
/// <remarks>
/// A factory for what takes one, and a provider for a container's logging. For one class with its own logger,
/// <see cref="RecordingLogger{T}"/> is enough.
/// </remarks>
public sealed class RecordingLoggers : ILoggerFactory, ILoggerProvider
{
    private readonly ConcurrentQueue<string> _categories = new();
    private readonly ConcurrentQueue<(string Category, string Message)> _entries = new();

    /// <summary>Gets the category of every logger made, in order.</summary>
    public IReadOnlyCollection<string> Categories => _categories;

    /// <summary>Gets every entry logged and the category it was logged under, in order.</summary>
    public IReadOnlyCollection<(string Category, string Message)> Entries => _entries;

    /// <inheritdoc cref="ILoggerFactory.CreateLogger"/>
    public ILogger CreateLogger(string categoryName)
    {
        _categories.Enqueue(categoryName);

        return new Logger(categoryName, _entries);
    }

    /// <inheritdoc/>
    /// <exception cref="NotSupportedException">Always: everything is kept here.</exception>
    public void AddProvider(ILoggerProvider provider) => throw new NotSupportedException();

    /// <inheritdoc/>
    public void Dispose()
    {
    }

    private sealed class Logger(string category, ConcurrentQueue<(string Category, string Message)> entries) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull
            => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
            => entries.Enqueue((category, formatter(state, exception)));
    }
}
