using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.TestSupport;
using Enigma.HardCopy.UI.Recovery;

namespace Enigma.HardCopy.UI.UnitTests.Recovery;

/// <summary>A real backup to recover, from Core's own encoder, and words that name themselves.</summary>
internal static class RecoveryFixtures
{
    internal const string FileName = BackupFixtures.FileName;

    internal static RecoveryWording Wording { get; } = new()
    {
        CodesFormat = "{0} of {1}",
        CodesUnknown = "codes unknown",
        MissingUnknown = "missing unknown",
        MissingNone = "missing none",
        DefaultFileName = "default-name",
        SavedFormat = "saved {0}",
        SavedUnverifiedFormat = "saved unverified {0}",
        SaveFailedFormat = "failed: {0}",
    };

    /// <summary>Bytes that do not compress, and so take several codes.</summary>
    internal static byte[] Content { get; } = BackupFixtures.IncompressibleBytes(2_000);

    internal static Task<EncodedBackup> EncodeAsync() => BackupFixtures.EncodeAsync(Content);

    /// <summary>The backup's metadata code, recording another hash than the file has.</summary>
    internal static string WrongHashCode(EncodedBackup backup)
        => BackupFixtures.MetadataCodeWith(backup, backup.Metadata with { Sha256Hex = new string('0', 64) });

    /// <summary>An intact code of the backup that carries <paramref name="bytes"/> under <paramref name="index"/>.</summary>
    internal static string Code(EncodedBackup backup, int index, byte[] bytes)
        => HeaderCodec.FormatCode(
            new CodeHeader(backup.BackupId, index, backup.Codes.Count - 1, Crc32.Compute(bytes)),
            Base32.Encode(bytes));
}
