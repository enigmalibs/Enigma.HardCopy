# CODE-REVIEW-3C44 — [Medium] Cancel the import and the read

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-3c44-cancel-import-read`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

Importing scans and reading the file to back up can be cancelled, and every token available is passed on.

## Finding

**ASYNC-01 — [Medium] Long operations sit behind a modal overlay with no cancellation, and available tokens are not passed** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — importing a folder of scans decodes every image in a loop behind an overlay that offers no Cancel (the code says so at `RecoverViewModel.cs:317-318`), and reading the file to back up has no limit and no way out either; `ReadAllBytesAsync`, `WriteAllBytesAsync` and `StartAsync` all take a token that these callers leave at its default.

*Rule* — dotnet-async *CancellationToken* (propagate the token to every awaited call; long-running loops check it per iteration).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:323-326`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:341`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:468`
- `src/Enigma.HardCopy.Desktop/ViewModels/BackupViewModel.cs:259`
- `src/Enigma.HardCopy.Recover/ViewModels/ScanSessionViewModel.cs:343`
- `src/Enigma.HardCopy.Recover/ViewModels/ScanSessionViewModel.cs:518`
- `src/Enigma.HardCopy.Recover.Android/CameraXScanner.cs:123`

## Context & constraints

- The pattern exists in `BackupViewModel.OnGenerateAsync`: a `CancellationTokenSource`, `CancelCommand`, and an overlay that takes the command.
- The final writes are left out on purpose: EXC-03 made them non-cancellable.

## Steps

1. `RecoverViewModel`: `CancelCommand`; the import checks the token per image and passes it to the read and the decode. What was read before the cancel stays, and the message says so.
2. `BackupViewModel`: the file read gets the same source and Cancel.
3. `ScanSessionViewModel`: pass the command's token to `ICameraScanner.StartAsync`; `CameraXScanner` passes its token to `GetProviderAsync`.
4. State at each write why it takes no token.
5. Tests: cancel in the middle of an import and of a read; both overlays offer the page's `CancelCommand`. Two existing tests assert the opposite and change.

## Acceptance criteria

- Cancelling after the first of two images keeps the first one's codes, skips the second and takes the overlay down.
- Cancelling a read keeps the file chosen before.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Cancelling inside one image's decode: the reader takes no token.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Tokens on the final writes | None, with a comment | A cancel there would only delete the file being written | Passing them, as the finding's locations suggest; EXC-03 rules it out |
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
