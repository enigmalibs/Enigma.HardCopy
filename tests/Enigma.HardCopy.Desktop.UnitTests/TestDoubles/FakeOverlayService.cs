using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Enigma.Avalonia.Desktop.Controls;
using Enigma.Avalonia.Desktop.Services;

namespace Enigma.HardCopy.Desktop.UnitTests.TestDoubles;

/// <summary>The control library's overlay service without a window.</summary>
internal sealed class FakeOverlayService : IOverlayService
{
    /// <summary>Gets or sets a value indicating whether the window handed its overlay over.</summary>
    internal bool HasHost { get; set; } = true;

    /// <summary>Gets what is on the overlay, or <see langword="null"/> when it is down.</summary>
    internal Control? Shown { get; private set; }

    /// <inheritdoc/>
    public void RegisterHost(Overlay presenter) => throw new NotSupportedException("The window's business.");

    /// <inheritdoc/>
    public Task ShowAsync(Control control) => Set(control);

    /// <inheritdoc/>
    public Task HideAsync() => Set(null);

    private Task Set(Control? control)
    {
        if (!HasHost)
        {
            throw new InvalidOperationException("No host is registered.");
        }

        Shown = control;

        return Task.CompletedTask;
    }
}
