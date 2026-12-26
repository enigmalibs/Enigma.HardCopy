# CODE-REVIEW-7866 — Normalise the recovered file name

**Item:** CODE-REVIEW-7866 — SEC-04 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-7866-normalise-file-name`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The name a backup records is made a plain file name when the backup is read: the last part of a path, on either separator,
without control characters, line breaks, spaces at the end or characters that turn the reading direction, at most 255
characters long with its extension kept. Ordinary names, emoji and Persian ones included, come through unchanged.

When nothing usable is left, both apps show and suggest their default name.

## Files/modules touched

- Created: `src/Enigma.HardCopy.Core/RecoveredFileName.cs`
- Modified: `BackupMetadataCodec.cs`, `BackupMetadata.cs` (documentation), `RecoveryProgress.cs`, `RecoveredFileWriter.cs`
- Tests: `BackupMetadataCodecTests`, `RecoveryProgressTests`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Visibility of the new class | Internal, tested through the codec | Nothing outside Core needs it |
| Zero-width joiners | Kept | Emoji and Persian names need them, and they do not turn the text |
| A name that is empty afterwards | The backup still reads | The name is not needed to rebuild the file |

## Deviations & follow-ups

- The plan says "trimmed", and also that the existing round-trip tests pass unchanged; one of them is a file whose name
  begins with spaces. Such a name is legal and comes back as it was; only spaces at the end go.
- The pages show the default name too, not only the picker: an empty line next to "File" would look broken.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1051 passed**, 0 failed. Fix cycles used: 1 (the
  name was first trimmed at both ends, see below).
- The existing round-trip tests, exotic names included, pass unchanged.

## Documentation sweep

- Nothing stale: the documents describe the name, not its cleaning.
