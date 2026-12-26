using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Enigma.HardCopy.UI.Services;

namespace Enigma.HardCopy.TestSupport;

/// <summary>
/// Stands in for the two questions. Each answer is set before the act; both default to <see langword="true"/>, so a test
/// that is not about the question reads as though the user agreed.
/// </summary>
public sealed class FakeConfirmationService : IConfirmationService
{
    private readonly List<(string Expected, string Actual)> _unverifiedSaveAsks = [];

    /// <summary>Gets or sets a value indicating whether the user saves the unverified file.</summary>
    public bool AgreeToUnverifiedSave { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the user gives the codes up.</summary>
    public bool AgreeToDiscard { get; set; } = true;

    /// <summary>Gets the two hashes of each unverified-save question, oldest first.</summary>
    public IReadOnlyList<(string Expected, string Actual)> UnverifiedSaveAsks => _unverifiedSaveAsks;

    /// <summary>Gets how many times the user was asked whether to give the codes up.</summary>
    public int DiscardAsks { get; private set; }

    /// <inheritdoc/>
    public Task<bool> ConfirmUnverifiedSaveAsync(
        string expectedSha256,
        string actualSha256,
        CancellationToken cancellationToken = default)
    {
        _unverifiedSaveAsks.Add((expectedSha256, actualSha256));

        return Task.FromResult(AgreeToUnverifiedSave);
    }

    /// <inheritdoc/>
    public Task<bool> ConfirmDiscardAsync(CancellationToken cancellationToken = default)
    {
        DiscardAsks++;

        return Task.FromResult(AgreeToDiscard);
    }
}
