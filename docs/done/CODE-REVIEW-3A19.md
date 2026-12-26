# CODE-REVIEW-3A19 — [Medium] Size limits on external input

**Item:** CODE-REVIEW-3A19 — SEC-02 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-3a19-input-size-limits`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

What comes from outside is measured before it is read, and refused with a sentence that names the limit.

- **`InputLimits` (Core):** 256 MiB for the file to back up, the recovered file and an image file; 150 megapixels for a
  picture.
- **`Stream.ReadToEndAsync(max)`:** one bounded read for the encoder and the picked file. A known length is checked
  first; the bytes are counted as they come in any case.
- **`ImageDecoder`:** reads the header with `SKCodec` and refuses the picture's size before allocating it.
- **`BackupMetadataCodec`:** a recorded size above the limit is not a metadata block, so decompression is bounded too.
- **Desktop pages:** `InputTooLargeException` becomes one message per page. An import carries on with the next image.

## Files/modules touched

- Created: `src/Enigma.HardCopy.Core/{InputLimits,InputTooLargeException,StreamExtensions}.cs`, and the tests
  `InputLimitsTests`, `StreamExtensionsTests` (Core) and `StorageProviderFileTests` (Desktop)
- Modified: `BackupEncoder`, `IBackupEncoder`, `BackupMetadataCodec`, `ImageDecoder`, `RecoverySession` (Core);
  `IPickedFile`, `StorageProviderFile`, both page ViewModels and the strings (Desktop); their tests and fixtures

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How an oversized picture is reported | The same exception as an oversized file | One catch and one sentence, which names both limits |
| Second limit inside the decompression | None | The codec already refuses the size it runs up to, so a second check could never fire |

## Deviations & follow-ups

- **Compatibility:** a backup of a file above 256 MiB, which an earlier version printed if it compressed well enough, is
  no longer recovered: its metadata code is reported as damaged. Version 1.5.0 or earlier still reads it.
- Line endings: nothing noticed.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **938 passed**, 0 failed. Fix cycles used: 0.
- 23 new tests: each limit at its edge and one past it, a PNG header claiming 50,000 × 50,000 pixels, a recorded size of
  `long.MaxValue`, streams with and without a length, and both messages.

## Documentation sweep

- Nothing stale. `BackupViewModel` said there was deliberately no limit; that comment now names the limits.
