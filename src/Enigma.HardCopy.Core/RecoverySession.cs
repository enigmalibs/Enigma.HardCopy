using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace Enigma.HardCopy.Core;

/// <summary>
/// One recovery in progress: codes go in, in any order and from any source, and the original file comes out
/// once they are all there.
/// </summary>
/// <remarks>
/// <para>
/// A recovery is not a function of its input, it is a process — pages get scanned twice, one symbol refuses
/// to read and gets typed in by hand, a sheet from a different backup turns up in the pile. So this is a
/// stateful session rather than a method: it accumulates codes, tells the user what is still missing, and
/// rebuilds the file only when nothing is.
/// </para>
/// <para>
/// <b>Nothing here throws over a bad code.</b> Every outcome a scan or a typo can produce is reported as an
/// <see cref="AddCodeResult"/> — see <see cref="AddCodeOutcome"/> — because during a recovery those are
/// ordinary events, not exceptional ones. Exceptions are reserved for programming and I/O errors.
/// </para>
/// <para>
/// <b>The session's identity comes from the first code it accepts.</b> That code fixes the backup ID, and anything
/// contradicting it is rejected from then on, so scans of two different backups cannot be spliced into one file. A
/// code is only allowed to fix it once it has passed its own checksum — a damaged code never gets to define what the
/// session is recovering.
/// </para>
/// <para>
/// <b>The rest of a header is a claim.</b> No checksum covers a code's index or its total, and a code typed by hand can
/// have either wrong and still pass. So no single code decides them. The total is the one most codes agree on: codes
/// are kept in one group per total, and the largest group is the recovery. An index two different codes claim is
/// decided by the user, who can look at the paper: the first code is held, the other one waits for
/// <see cref="ReplaceHeld"/> or <see cref="KeepHeld"/>.
/// </para>
/// <para>
/// <b>Integrity is checked twice, at two different scales.</b> Every code carries a CRC-32 of its own bytes,
/// caught here at the code that contains it, and the metadata block carries the SHA-256 of the whole
/// original file, checked once at the end by <see cref="TryAssemble"/>. The first tells the user which code
/// to re-scan; only the second can say the recovery is intact.
/// </para>
/// <para>
/// Each call is atomic, so a session may be handed to background work — a UI importing several images at
/// once — without further synchronisation. A <i>sequence</i> of calls is not atomic: reading
/// <see cref="Status"/> and then calling <see cref="TryAssemble"/> is two operations, and something may have
/// arrived in between.
/// </para>
/// </remarks>
public sealed class RecoverySession
{
    /// <summary>
    /// The buffer size used while decompressing. Large enough that a backup of a few hundred kilobytes is a
    /// handful of reads, small enough to be irrelevant to memory.
    /// </summary>
    private const int DecompressionWindowInBytes = 8192;

    /// <summary>
    /// Decodes the metadata block strictly: bytes that are not valid UTF-8 are damage the checksum could not
    /// catch, and the replacement characters a tolerant decoder would substitute would silently mangle the
    /// file name a recovery is supposed to restore.
    /// </summary>
    private static readonly UTF8Encoding _strictUtf8 = new(
        encoderShouldEmitUTF8Identifier: false,
        throwOnInvalidBytes: true);

    private readonly Lock _gate = new();
    private readonly Dictionary<int, CodeGroup> _groups = [];

    private string? _backupId;

    /// <summary>The group that is being recovered: the largest one, or the first of several as large.</summary>
    private CodeGroup? _leading;

    /// <summary>
    /// Gets a snapshot of how far the recovery has got — which backup, what is known about the file, and
    /// which codes are still missing.
    /// </summary>
    /// <remarks>
    /// Each read builds a fresh snapshot, and walks the indexes until it has listed enough missing ones to do
    /// it. That is a few hundred comparisons for a backup of a few hundred kilobytes, and it keeps the returned
    /// value immune to whatever arrives next — which is what makes it safe to hand straight to a UI.
    /// </remarks>
    public RecoveryStatus Status
    {
        get
        {
            lock (_gate)
            {
                return new RecoveryStatus
                {
                    BackupId = _backupId,
                    Metadata = _leading?.Metadata,
                    TotalChunks = _leading?.Total,
                    ReceivedChunks = _leading?.ChunkCount ?? 0,
                    MissingIndexes = GetMissingIndexes(),
                    ConflictingIndexes = _leading is null ? [] : [.. _leading.Rivals.Keys.Order()],
                };
            }
        }
    }

    /// <summary>
    /// Offers one code to the recovery — as scanned, or as typed by hand. Whitespace and case are normalized
    /// first, so a code split across several lines or entered in lower case is accepted.
    /// </summary>
    /// <param name="code">
    /// The code text. May be <see langword="null"/>, empty or nonsense, which is reported as
    /// <see cref="AddCodeOutcome.Malformed"/> rather than thrown.
    /// </param>
    /// <returns>What became of the code.</returns>
    public AddCodeResult AddCode(string? code)
    {
        if (!HeaderCodec.TryParseCode(code, out CodeHeader header, out string? payload))
        {
            return AddCodeResult.Malformed();
        }

        lock (_gate)
        {
            if (_backupId is not null && !string.Equals(header.BackupId, _backupId, StringComparison.Ordinal))
            {
                return AddCodeResult.WrongBackup(header.Index, header.BackupId);
            }

            // The CRC-32 covers the payload only, so this is the last check that can be trusted absolutely:
            // everything after it reasons about a header that no checksum protects.
            if (!Base32.TryDecode(payload, out byte[]? bytes) || Crc32.Compute(bytes) != header.Crc)
            {
                return AddCodeResult.BadCrc(header.Index);
            }

            return Store(header, bytes);
        }
    }

    /// <summary>
    /// Settles a conflict in favour of the newer code: it takes the place of the one held, which is forgotten.
    /// </summary>
    /// <param name="index">The barcode index two different codes claim.</param>
    /// <returns><see langword="true"/> if there was such a conflict.</returns>
    /// <remarks>
    /// The code that is replaced is not kept anywhere: if its index was the mistake, nothing says what the right one is.
    /// It is offered again, with the right index, through <see cref="AddCode"/>.
    /// </remarks>
    public bool ReplaceHeld(int index)
    {
        lock (_gate)
        {
            if (_leading is null || !_leading.Rivals.Remove(index, out StoredCode rival))
            {
                return false;
            }

            _leading.Held[index] = rival;

            return true;
        }
    }

    /// <summary>Settles a conflict in favour of the code held: the newer one is forgotten.</summary>
    /// <param name="index">The barcode index two different codes claim.</param>
    /// <returns><see langword="true"/> if there was such a conflict.</returns>
    public bool KeepHeld(int index)
    {
        lock (_gate)
        {
            return _leading is not null && _leading.Rivals.Remove(index);
        }
    }

    /// <summary>
    /// Reads every code in an imported image and offers each one to the recovery. A scanned page carries a
    /// dozen codes, and each is reported separately, so a single smudged symbol does not fail the import.
    /// </summary>
    /// <param name="image">
    /// The image's bytes — PNG, JPEG or BMP — read from the stream's current position to its end.
    /// </param>
    /// <returns>
    /// What was found in the image and what became of each code, or
    /// <see cref="ImageScanResult.Unreadable"/> when the bytes are not a decodable image.
    /// </returns>
    /// <remarks>
    /// Decoding is CPU-bound and synchronous, and this method does not choose a thread for the caller: a UI
    /// caller imports images from a background task.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="image"/> is <see langword="null"/>.</exception>
    /// <exception cref="InputTooLargeException">
    /// The picture has more than <see cref="InputLimits.MaxImagePixelCount"/> pixels. The session is unchanged.
    /// </exception>
    public ImageScanResult AddImage(Stream image)
    {
        ArgumentNullException.ThrowIfNull(image);

        if (!ImageDecoder.TryReadCodes(image, out IReadOnlyList<string>? codes))
        {
            return ImageScanResult.Unreadable;
        }

        List<AddCodeResult> results = new(codes.Count);
        foreach (string code in codes)
        {
            results.Add(AddCode(code));
        }

        return ImageScanResult.Scanned(results);
    }

    /// <summary>
    /// Rebuilds the original file, if everything needed is present: the chunks are concatenated in index
    /// order, decompressed when the metadata block says they form a gzip stream, and the result is checked
    /// against the SHA-256 recorded when the backup was made.
    /// </summary>
    /// <returns>
    /// The rebuilt file and whether its hash matched — or <see cref="AssemblyOutcome.Incomplete"/> when the
    /// metadata block or a chunk is still missing. Never throws over missing or contradictory codes.
    /// </returns>
    /// <remarks>
    /// A mismatched hash still returns the bytes, so a user who understands what they are looking at can
    /// keep them; nothing else in this application may present them as a successful recovery.
    /// </remarks>
    public AssemblyResult TryAssemble()
    {
        lock (_gate)
        {
            if (_leading is not { Metadata: { } metadata } codes || codes.ChunkCount != codes.Total)
            {
                return AssemblyResult.Incomplete(_leading?.Metadata);
            }

            if (metadata.IsEncrypted)
            {
                return AssemblyResult.EncryptionUnsupported(metadata);
            }

            byte[] payload = Concatenate(codes);
            byte[] content;
            if (metadata.IsCompressed)
            {
                if (!TryDecompress(payload, metadata.OriginalSizeInBytes, out byte[]? decompressed))
                {
                    return AssemblyResult.DecompressionFailed(metadata);
                }

                content = decompressed;
            }
            else
            {
                content = payload;
            }

            string sha256Hex = Convert.ToHexStringLower(SHA256.HashData(content));

            // The metadata codec normalizes the recorded hash to lower case, but a caller-built
            // BackupMetadata need not have, and the comparison is too important to depend on that.
            if (!string.Equals(sha256Hex, metadata.Sha256Hex, StringComparison.OrdinalIgnoreCase))
            {
                return AssemblyResult.HashMismatch(content, sha256Hex, metadata);
            }

            // The hash vouches for every code that was held, so whatever contradicted one of them is answered.
            codes.Rivals.Clear();

            return AssemblyResult.Verified(content, sha256Hex, metadata);
        }
    }

    /// <summary>
    /// Puts a verified code into the group of codes that claim the same total, and lets that group take the lead if this
    /// makes it the largest.
    /// </summary>
    private AddCodeResult Store(CodeHeader header, byte[] bytes)
    {
        BackupMetadata? metadata = null;

        // Intact bytes that are not a metadata block mean this code was produced by something else — the
        // checksum vouches for the bytes, so there is nothing to re-scan.
        if (header.IsMetadata && !TryReadMetadata(bytes, out metadata))
        {
            return AddCodeResult.Malformed(header.Index);
        }

        _backupId ??= header.BackupId;
        if (!_groups.TryGetValue(header.Total, out CodeGroup? group))
        {
            group = new CodeGroup(header.Total);
            _groups.Add(header.Total, group);
        }

        AddCodeResult result = group.Add(header.Index, new StoredCode(bytes, metadata));

        // More, not as many: on a tie the total that was there first stays, so a stray code never moves the recovery.
        if (_leading is null || group.Held.Count > _leading.Held.Count)
        {
            _leading = group;
        }

        // A code outside the leading group is kept, because its group may still turn out to be the right one. Until then
        // it contradicts the recovery and does not advance it.
        return ReferenceEquals(group, _leading) ? result : AddCodeResult.Conflict(header.Index);
    }

    private IReadOnlyList<int> GetMissingIndexes()
    {
        if (_leading is null)
        {
            return [];
        }

        // Not sized by the total: that is a number a code claimed, not one that was counted.
        List<int> missing = [];
        for (int index = 1;
            index <= _leading.Total && missing.Count < RecoveryStatus.MaxListedMissingIndexes;
            index++)
        {
            if (!_leading.Held.ContainsKey(index))
            {
                missing.Add(index);
            }
        }

        return missing;
    }

    /// <summary>
    /// Joins the data chunks in index order. Every index from 1 to the group's total is present by
    /// construction — indexes above the total are rejected when a code is parsed, index 0 is the metadata
    /// block, and the count has been checked — so a missing key here would be a bug, and throwing is right.
    /// </summary>
    private static byte[] Concatenate(CodeGroup codes)
    {
        int length = 0;
        for (int index = 1; index <= codes.Total; index++)
        {
            length += codes.Held[index].Bytes.Length;
        }

        byte[] payload = new byte[length];
        int offset = 0;
        for (int index = 1; index <= codes.Total; index++)
        {
            byte[] chunk = codes.Held[index].Bytes;
            chunk.CopyTo(payload, offset);
            offset += chunk.Length;
        }

        return payload;
    }

    private static bool TryReadMetadata(byte[] bytes, [NotNullWhen(true)] out BackupMetadata? metadata)
    {
        string text;
        try
        {
            text = _strictUtf8.GetString(bytes);
        }
        catch (DecoderFallbackException)
        {
            metadata = null;
            return false;
        }

        return BackupMetadataCodec.TryParse(text, out metadata);
    }

    private static bool TryDecompress(byte[] payload, long maxLength, [NotNullWhen(true)] out byte[]? content)
    {
        content = null;
        try
        {
            using MemoryStream compressed = new(payload);
            using GZipStream gzip = new(compressed, CompressionMode.Decompress);
            using MemoryStream buffer = new();

            byte[] window = new byte[DecompressionWindowInBytes];
            int read;
            while ((read = gzip.Read(window, 0, window.Length)) > 0)
            {
                if (buffer.Length + read > maxLength)
                {
                    // A stream that expands past the size the metadata block records cannot be the file that
                    // block describes, and stopping here is also what keeps a damaged — or deliberately
                    // crafted — backup from being decompressed into memory without limit: the metadata codec refuses
                    // a recorded size above InputLimits.MaxFileSizeInBytes.
                    return false;
                }

                buffer.Write(window, 0, read);
            }

            content = buffer.ToArray();
            return true;
        }
        catch (InvalidDataException)
        {
            // Not a gzip stream, or its own trailer disagrees with its contents.
            return false;
        }
    }

    /// <summary>A code that passed its checksum: its bytes, and what they say when they are the metadata block.</summary>
    private readonly record struct StoredCode(byte[] Bytes, BackupMetadata? Metadata);

    /// <summary>The codes that agree on how many data chunks the backup is made of.</summary>
    private sealed class CodeGroup(int total)
    {
        /// <summary>Gets the number of data chunks these codes claim.</summary>
        public int Total { get; } = total;

        /// <summary>Gets the codes by index, the metadata block among them.</summary>
        public Dictionary<int, StoredCode> Held { get; } = [];

        /// <summary>Gets, per index, the last code that claimed it with other bytes than the one held.</summary>
        public Dictionary<int, StoredCode> Rivals { get; } = [];

        public BackupMetadata? Metadata
            => Held.TryGetValue(HardCopyFormat.MetadataIndex, out StoredCode code) ? code.Metadata : null;

        /// <summary>Gets the number of data chunks held, which leaves out the metadata block.</summary>
        public int ChunkCount => Metadata is null ? Held.Count : Held.Count - 1;

        public AddCodeResult Add(int index, StoredCode code)
        {
            if (Held.TryAdd(index, code))
            {
                return AddCodeResult.Accepted(index);
            }

            if (Held[index].Bytes.AsSpan().SequenceEqual(code.Bytes))
            {
                return AddCodeResult.Duplicate(index);
            }

            Rivals[index] = code;

            return AddCodeResult.Conflict(index);
        }
    }
}
