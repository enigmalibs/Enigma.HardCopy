# CODE-REVIEW-AD01-PHASE01 — Read each symbol back

**Item:** CODE-REVIEW-AD01 — [Medium] Decode what is printed (TEST-02)
**Branch:** `review/code-review-ad01-phase01-read-symbols-back`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

`PdfComposer` reads every rendered symbol back with `ImageDecoder`, as a recovery would, before it makes the document. A symbol
that does not read as exactly its code ends in `UnreadableCodeException`: no PDF is made, and the page says which code failed
and what to try.

## Files/modules touched

- Created: `UnreadableCodeException.cs`
- Modified: `PdfComposer.cs`, `IPdfComposer.cs`, `Enigma.HardCopy.Core.csproj` (internals visible to its tests);
  `BackupViewModel.cs`, `IBackupPdfBuilder.cs`, `Strings.resx`, `Strings.cs`
- Tests: `PdfComposerTests.cs`, `BackupViewModelTests.cs`

## Deviations & follow-ups

- What is read back is each symbol's picture, not the finished PDF: PHASE02 tests that step.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the check lives | Inside `PdfComposer` | No caller can forget it |
| How a test spoils a symbol | An internal constructor taking the renderer | The public surface stays as it was |
| Threads | Reading back uses half of the processor; rendering stays sequential | Reading takes about four times as long as rendering |
| Advice to the user | Generate again, or another density | Every backup has a new ID, hence other symbols |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1139 passed**, 0 failed. Fix cycles used: 0 (one compile error in the
  new tests, before any suite ran). 7 tests added.
- No false alarm: 6,503 random full-size symbols and 6,144 of short backups, over the three densities, all read back as
  their code; so did all 29 symbols of a small backup at each of 1, 2, 3, 4, 6, 8, 16 and 32 pixels per module.
- Time, 16 threads: 100 KB, 0.2 of 0.7 s; 1 MB, 1.5 of 5.9 s; 2 MB at *Large*, 2.5 of 13.4 s.

## Documentation sweep

- Nothing stale.
