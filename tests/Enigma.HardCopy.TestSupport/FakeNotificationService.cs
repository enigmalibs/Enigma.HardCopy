using System;
using System.Collections.Generic;
using Enigma.HardCopy.UI;
using Enigma.HardCopy.UI.Services;

namespace Enigma.HardCopy.TestSupport;

/// <summary>Stands in for the info bar: it keeps every outcome that was published instead of showing it.</summary>
public sealed class FakeNotificationService : INotificationService
{
    private readonly List<StatusMessage> _published = [];

    /// <summary>Gets every outcome published, oldest first.</summary>
    public IReadOnlyList<StatusMessage> Published => _published;

    /// <summary>Gets the outcome published last, or <see langword="null"/> when there was none.</summary>
    public StatusMessage? Last => _published.Count == 0 ? null : _published[^1];

    /// <inheritdoc/>
    public void Publish(StatusMessage message)
    {
        ArgumentNullException.ThrowIfNull(message);

        _published.Add(message);
    }

    /// <summary>Forgets what was published while a test was getting ready.</summary>
    public void Clear() => _published.Clear();
}
