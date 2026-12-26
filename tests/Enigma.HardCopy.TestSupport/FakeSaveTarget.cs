using System;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.UI.Services;

namespace Enigma.HardCopy.TestSupport;

/// <summary>A destination that keeps what was written to it, or fails on the attempt.</summary>
/// <param name="name">The destination's name.</param>
/// <param name="failure">What the write throws, or <see langword="null"/> when it succeeds.</param>
public sealed class FakeSaveTarget(string name = "out.bin", Exception? failure = null) : ISaveTarget
{
    /// <inheritdoc/>
    public string Name { get; } = name;

    /// <inheritdoc/>
    public string Location => $"/tmp/{Name}";

    /// <summary>Gets what was written, or <see langword="null"/> if nothing was.</summary>
    public byte[]? Written { get; private set; }

    /// <summary>Gets or sets what runs when the write starts, with the token it was given.</summary>
    public Action<CancellationToken>? Writing { get; set; }

    /// <inheritdoc/>
    public Task WriteAllBytesAsync(byte[] content, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);

        Writing?.Invoke(cancellationToken);
        if (failure is not null)
        {
            return Task.FromException(failure);
        }

        Written = [.. content];

        return Task.CompletedTask;
    }
}
