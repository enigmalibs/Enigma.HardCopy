# CODE-REVIEW-3206 — [Medium] Delete partial files on failure

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-3206-delete-partial-files`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

A write that fails or is cancelled leaves no truncated file under the name the user chose.

## Finding

**EXC-03 — [Medium] A failed or cancelled write leaves a truncated file under the chosen name** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — the target is truncated (`SetLength(0)`) and then written in place, with the user's cancel token in the Desktop backup flow: a full disk, a removed drive or a Cancel during the write leaves a partial PDF or a partial recovered file under the name the user chose, and whatever that file held before is already gone. The message says the write failed or was cancelled; the file on disk says otherwise.

*Rule* — review-standards *Severities* (data loss on a save path); no checklist row covers a non-atomic write, reported under `EXC` as failure handling of a write.

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/Services/StorageProviderSaveTarget.cs:34-45`
- `src/Enigma.HardCopy.Recover/Services/StorageProviderSaveTarget.cs:31-42`
- `src/Enigma.HardCopy.Desktop/ViewModels/BackupViewModel.cs:334`

## Context & constraints

- `StorageProviderSaveTarget` is one type since SOLID-02.
- `IStorageFile` offers no rename, and on Android the target is a document provider's URI, so writing to a temporary file beside it is not available.

## Steps

1. `WriteAllBytesAsync`: once the stream is open, any failure or cancellation disposes the stream, deletes the file with `IStorageFile.DeleteAsync` and rethrows the original exception. A failing delete does not replace it.
2. `BackupViewModel`: check the token before the write and pass none into it: the buffer is in memory, and a cancel at that point would only destroy the file.
3. Tests with a fake `IStorageFile`: a failing write deletes and rethrows; a failing open deletes nothing; a failing delete keeps the first exception; a success deletes nothing.

## Acceptance criteria

- The four cases above are pinned by tests.
- Cancelling a generation before the write leaves an existing destination untouched.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Restoring what the overwritten file held before: the platform gives no way to.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Atomic write | Delete on failure, as the review recommends | `IStorageFile` cannot rename, and document providers have no sibling path | Temporary file and move, for local paths only: two behaviours for one contract |
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
