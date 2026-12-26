using Enigma.HardCopy.Core;

namespace Enigma.HardCopy.TestSupport;

/// <summary>
/// Hands out one known backup ID, so that a test can assert on it, or build a second, deliberately foreign backup.
/// </summary>
/// <param name="backupId">The ID.</param>
public sealed class FixedBackupIdGenerator(string backupId) : IBackupIdGenerator
{
    /// <summary>The ID of a generator that was given none.</summary>
    public const string DefaultBackupId = "K7QA";

    /// <summary>Initializes a new instance that hands out <see cref="DefaultBackupId"/>.</summary>
    public FixedBackupIdGenerator()
        : this(DefaultBackupId)
    {
    }

    /// <inheritdoc/>
    public string NewBackupId() => backupId;
}
