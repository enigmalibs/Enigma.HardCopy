using System;
using System.Threading.Tasks;
using Enigma.Avalonia.Desktop.Controls.InfoBar;
using Enigma.Avalonia.Desktop.Services;

namespace Enigma.HardCopy.UI.UnitTests.TestDoubles;

/// <summary>
/// The control library's info bar service without a window. As the real one's, its task ends when the bar closes.
/// </summary>
internal sealed class FakeInfoBarService : IInfoBarService
{
    /// <summary>Gets what ends when the user closes the bar.</summary>
    internal TaskCompletionSource Closed { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gets or sets a value indicating whether the window handed its bar over.</summary>
    internal bool HasHost { get; set; } = true;

    /// <summary>Gets the bar as it was last shown.</summary>
    internal InfoBar? Shown { get; private set; }

    /// <inheritdoc/>
    public void RegisterHost(InfoBar infoBar) => throw new NotSupportedException("The window's business.");

    /// <inheritdoc/>
    public Task ShowAsync(Action<InfoBar>? configure = null)
    {
        if (!HasHost)
        {
            throw new InvalidOperationException("No host is registered.");
        }

        InfoBar bar = new();
        configure?.Invoke(bar);
        Shown = bar;

        return Closed.Task;
    }

    /// <inheritdoc/>
    public Task HideAsync() => Task.CompletedTask;
}
