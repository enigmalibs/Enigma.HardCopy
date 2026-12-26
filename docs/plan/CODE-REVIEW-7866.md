# CODE-REVIEW-7866 — [Low] Normalise the recovered file name

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-7866-normalise-file-name`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A name read from a metadata block is a plain leaf name before either app shows it or suggests it.

## Finding

**SEC-04 — [Low] The recovered file's name is taken from the metadata block as-is** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — any non-empty string is accepted as the file name, shown on screen and handed to the save picker as its suggestion: a crafted or damaged backup can propose separators, control or bidirectional characters, or a misleading extension. Low because the user still confirms the destination in the picker and no path is built from it.

*Rule* — review-standards `reference/security.md` §Paths and files (*Path traversal*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Core/BackupMetadataCodec.cs:89`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:411`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:445`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:456`
- `src/Enigma.HardCopy.Recover/ViewModels/ScanSessionViewModel.cs:452`
- `src/Enigma.HardCopy.Recover/ViewModels/ScanSessionViewModel.cs:498`
- `src/Enigma.HardCopy.Recover/ViewModels/ScanSessionViewModel.cs:508`

## Context & constraints

- The name is written on one system and read on another, so both separators count on both.
- The metadata's bytes decide duplicates, not the parsed name.

## Steps

1. `RecoveredFileName.Normalize` in Core: the part after the last `/` or `\`, without control and bidirectional characters, trimmed, cut to 255 characters with its extension kept, and `.` / `..` refused.
2. Apply it in `BackupMetadataCodec.TryParse`. When nothing is left, the name is empty and both apps fall back to their default.
3. Tests: separators, bidirectional override, control characters, length, a name with nothing left, and ordinary names unchanged.

## Acceptance criteria

- `..\..\evil.exe` becomes `evil.exe`; `report\u202Efdp.exe` loses the override.
- Every existing round-trip test passes unchanged.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Judging a file's extension.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Nothing left of the name | An empty name, and the apps' existing fallback | The default name is a localised string, which Core has none of | Refusing the metadata block, which would make the file unrecoverable |
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
