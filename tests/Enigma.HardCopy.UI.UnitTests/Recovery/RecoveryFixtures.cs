using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Enigma.HardCopy.Core;
using Enigma.HardCopy.UI.Recovery;
using Xunit;

namespace Enigma.HardCopy.UI.UnitTests.Recovery;

/// <summary>A real backup to recover, from Core's own encoder, and words that name themselves.</summary>
internal static class RecoveryFixtures
{
    internal const string FileName = "secret.key";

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
    internal static byte[] Content { get; } = CreateContent();

    internal static async Task<EncodedBackup> EncodeAsync()
    {
        BackupEncoder encoder = new(new RandomBackupIdGenerator(), TimeProvider.System);
        using MemoryStream stream = new(Content, writable: false);

        return await encoder.EncodeAsync(
            stream,
            FileName,
            EncodeOptions.FromPreset(ChunkSizePreset.Small),
            TestContext.Current.CancellationToken);
    }

    /// <summary>The backup's metadata code, recording another hash than the file has.</summary>
    internal static string WrongHashCode(EncodedBackup backup)
        => MetadataCode(backup, backup.Metadata with { Sha256Hex = new string('0', 64) });

    internal static string MetadataCode(EncodedBackup backup, BackupMetadata metadata)
        => Code(backup, 0, Encoding.UTF8.GetBytes(BackupMetadataCodec.Format(metadata)));

    /// <summary>An intact code of the backup that carries <paramref name="bytes"/> under <paramref name="index"/>.</summary>
    internal static string Code(EncodedBackup backup, int index, byte[] bytes)
        => HeaderCodec.FormatCode(
            new CodeHeader(backup.BackupId, index, backup.Codes.Count - 1, Crc32.Compute(bytes)),
            Base32.Encode(bytes));

    private static byte[] CreateContent()
    {
        byte[] content = new byte[2_000];
        new Random(1).NextBytes(content);

        return content;
    }
}
