# CODE-REVIEW-49CD-PHASE01 — Shared recovery presentation

**Item:** CODE-REVIEW-49CD — SOLID-01 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-49cd-phase01-recovery-presentation`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

What both recovery pages know and do about a recovery is written once, in the UI library:

- **`RecoveryProgress`** holds the session, its snapshot and a rebuilt file that did not verify. Both views bind to it.
- **`RecoveredFileWriter`** asks before unverified bytes are written, asks where, writes, and says what came of it.
- **`RecoveryWording`** carries the texts that differ between the two apps.

The desktop's progress bar now counts the metadata code, and its missing codes read as ranges, as on the phone.

## Files/modules touched

- Created: `src/Enigma.HardCopy.UI/Recovery/{RecoveryProgress,RecoveryWording,RecoveredFileWriter,RecoveredFileSave}.cs`,
  `src/Enigma.HardCopy.{Desktop,Recover}/Resources/RecoveryTexts.cs`,
  `tests/Enigma.HardCopy.UI.UnitTests/Recovery/{RecoveryProgressTests,RecoveredFileWriterTests,RecoveryFixtures}.cs`
- Moved to the UI library: `IndexRanges` and its tests, `IRecoveredFileSaver`
- Modified: both recovery ViewModels and views, both registrations, the string resources of the three projects, the
  desktop's picker service, the UI library's and its tests' project files, the ViewModel tests, `README.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| How the views reach the shared members | `{Binding Progress.…}` | Forwarding properties would keep the duplicated projection |
| The question before an unverified save | In the writer, for both apps | It is the application's central promise; a page cannot forget it |
| The desktop's picker for a recovered file | The phone's `IRecoveredFileSaver` | One seam for one question; `IFileDialogService` loses the method |
| Tests of the two missing-code limits on the desktop | Replaced by tests of the shared class | The desktop's own limit is gone |

## Deviations & follow-ups

- A desktop file picker that fails is now reported as a failed save, as on the phone. It used to reach the error dialog.
- `RecoverViewModel` takes five collaborators and a logger until PHASE02.
- Neither page was looked at on a screen.
- `docs/done/CODE-REVIEW-3159-PHASE01.md` said 0 fix cycles; it was 1. Corrected with this dev.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **969 passed**, 0 failed. Fix cycles used: 1 — the UI tests lacked
  SkiaSharp's native library, which the new image test needs.
- The documentation build reports no broken reference beyond the four known ones.

## Documentation sweep

- `README.md`, project table: what the UI library holds.
