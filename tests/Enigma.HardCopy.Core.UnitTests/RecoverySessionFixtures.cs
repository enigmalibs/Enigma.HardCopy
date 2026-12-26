using System.Threading.Tasks;

namespace Enigma.HardCopy.Core.UnitTests;

/// <summary>
/// The backup the tests of a recovery session work on.
/// </summary>
internal static class RecoverySessionFixtures
{
    /// <summary>
    /// The fixture size. At the default chunk size this is six data chunks plus the metadata block — enough
    /// for out-of-order, partial and conflicting cases to be distinguishable, small enough to stay quick.
    /// </summary>
    internal const int FixtureSizeInBytes = 6_000;

    internal static Task<EncodedBackup> BackupAsync()
        => RecoveryFixtures.EncodeAsync(RecoveryFixtures.Incompressible(FixtureSizeInBytes));
}
