# CODE-REVIEW-49CD-PHASE02 — One interaction facade

**Item:** CODE-REVIEW-49CD — SOLID-01 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-49cd-phase02-interaction-facade`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

| ViewModel | Collaborators before | Now, besides the logger |
|---|---|---|
| `BackupViewModel` | encoder, composer, dialogs, overlay, notifications | builder, dialogs, interaction |
| `RecoverViewModel` | dialogs, overlay, notifications, confirmations, writer | dialogs, writer, interaction |
| `ScanSessionViewModel` | scanner, haptics, writer, notifications, confirmations | scanner, haptics, writer, interaction |

- **`IUserInteraction`** (UI library) publishes an outcome and asks before codes are thrown away.
- **`IPageInteraction`** (desktop) adds a run behind the modal card. The card comes down however the run ends, in one place
  instead of three.
- **`IBackupPdfBuilder`** (desktop) turns a file into its PDF and reports the two stages.

## Files/modules touched

- Created: `src/Enigma.HardCopy.UI/Services/{IUserInteraction,UserInteraction}.cs`,
  `src/Enigma.HardCopy.Desktop/Services/{IPageInteraction,PageInteraction,IBackupPdfBuilder,BackupPdfBuilder,BackupPdf,BackupStage}.cs`,
  `tests/Enigma.HardCopy.Desktop.UnitTests/Services/{PageInteractionTests,BackupPdfBuilderTests}.cs`
- Modified: the three ViewModels, both registrations, and the tests that construct them

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The overlay in the shared interface | No: the desktop's own interface extends the shared one | The phone has no overlay and would implement it with nothing |
| The unverified-save question in the facade | No | Only `RecoveredFileWriter` asks it, through the confirmation service |
| Doubles for the facade | None: the tests put the real one over the existing doubles | The shell tests keep checking the overlay and the info bar |
| How a stage is reported | A callback, not `IProgress<T>` | `Progress<T>` posts, and the stage would arrive after the work it names |

## Deviations & follow-ups

- The commands are enabled again just after the card is gone, not just before.
- The desktop application was not started for this dev.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **978 passed**, 0 failed. Fix cycles used: 0.
- Every shell test passes; only the way it builds its ViewModel changed.
- The documentation build reports no broken reference beyond the four known ones.

## Documentation sweep

- Nothing stale.
