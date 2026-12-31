# CODE-REVIEW-7C14 — [High] Check what a save wrote

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-7c14-check-saved-file`
**Run:** feature/2026-12-31-packages-review-rail

## Objective

A save is reported only when the bytes at the destination are the ones that were meant.

## Finding

**EXC-01 — [High] Overwriting a longer file through a non-seekable stream can leave its tail, and the save is still reported** (`docs/review/2026-12-31-solution.md`)

*Why it matters* — `WriteAllBytesAsync` empties the destination only when the stream can seek. A desktop file stream can; the stream an Android document provider hands out cannot, and whether it opens truncated is up to the provider, as the comment at lines 46-48 says. Saving a recovered file over an existing, longer document can then leave the old file's tail after the new bytes: a corrupt key file, reported as saved, and for a verified recovery as matching its hash, because the hash was checked on the bytes in memory and not on the file. The only test of the case writes to a seekable `MemoryStream`. Not reproduced here: it needs a phone, and which open mode Avalonia.Android 12.1.4 passes to the content resolver was not checked.

*Rule* — review-standards `reference/exceptions.md` §Catch blocks (a failed write reported as success); `reference/tests.md` §Presence (happy path only).

Locations, at `bd3052c`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.UI/Services/StorageProviderSaveTarget.cs:41-55`
- `tests/Enigma.HardCopy.UI.UnitTests/Services/StorageProviderSaveTargetTests.cs:31-39`
- `tests/Enigma.HardCopy.TestSupport/FakeStorageFile.cs:103`

## Context & constraints

- Which open mode a document provider honours cannot be known here, so the result must not depend on it.
- A provider that writes but does not let the file be read back exists too (a write-only grant).

## Steps

1. After the write, reopen the file, and compare its length and SHA-256 with the content.
2. On a mismatch delete it and throw an `IOException`, the failure path that exists.
3. `FakeStorageFile`: a non-seekable stream that does not truncate, and a file that cannot be read back. Tests for both.

## Acceptance criteria

- Overwriting a longer file through a stream that neither seeks nor truncates is reported as a failure, and leaves no file.
- A file that cannot be read back is reported as a failure that says so; it is not deleted.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Writing to a temporary file and renaming it: the storage API has no rename on a phone.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The file cannot be read back | Fail, and keep the file | Reporting an unchecked file as saved is the finding; deleting it could destroy a good copy | Reporting success; deleting it |
| Item shape | One item for this finding | The spec asks for a roadmap item per issue, with its severity in the title | One item with 13 phases, the house default for a review |
