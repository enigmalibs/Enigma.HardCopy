# CODE-REVIEW-3206 — [Medium] Delete partial files on failure

**Item:** CODE-REVIEW-3206 — EXC-03 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-3206-delete-partial-files`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

A save that fails or is cancelled part-way no longer leaves a truncated file under the name the user chose.

- **`StorageProviderSaveTarget`:** once the file is open, any failure closes the stream, deletes the file and lets the
  original exception through. A delete that fails too is traced and does not replace it. A token that is already
  cancelled stops the write before the file is opened, so an existing file stays whole.
- **`BackupViewModel`:** the PDF is complete in memory before the write, so the write is now the point of no return. The
  token is checked just before it, none is passed in, and *Cancel* is disabled from there on.

Both apps save through this one class, so both are covered.

## Files/modules touched

- Created: `tests/Enigma.HardCopy.TestSupport/FakeStorageFile.cs`,
  `tests/Enigma.HardCopy.UI.UnitTests/Services/StorageProviderSaveTargetTests.cs`
- Modified: `src/Enigma.HardCopy.UI/Services/{ISaveTarget,StorageProviderSaveTarget}.cs`,
  `src/Enigma.HardCopy.Desktop/ViewModels/BackupViewModel.cs`, `BackupViewModelTests.cs`, `FakeSaveTarget.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| *Cancel* during the write | Disabled | Offering a button that does nothing would be a lie |
| A delete that fails | `Trace`, with the exception's type only | The class has no logger, and a message may name the file |
| Faking `IStorageFile` | A `DispatchProxy` over an in-memory file | Avalonia's reference assembly does not let user code implement the interface |

## Deviations & follow-ups

- A file that is replaced is lost when the write over it fails: the platform empties it on opening and offers no rename.
  This is recorded in the plan as out of scope.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **910 passed**, 0 failed. Fix cycles used: 0.
- 8 new tests: success, replacing a longer file, failure part-way, cancellation before and after opening, a file that
  cannot be opened, a failing delete, and a generation that can no longer be cancelled once it writes.

## Documentation sweep

- Nothing stale.
