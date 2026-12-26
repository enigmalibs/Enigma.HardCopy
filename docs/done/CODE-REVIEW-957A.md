# CODE-REVIEW-957A — Information log trail

**Item:** CODE-REVIEW-957A — LOG-02 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-957a-information-trail`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

A console log now tells what the app did before something went wrong, one `Information` line each: the desktop app started
(version and theme), a backup was written (codes and pages), a file was rebuilt (codes, and whether its hash matches).

The lines hold counts only. No file name, no hash, no code, no path.

## Files/modules touched

- Modified: `DesktopHost.cs`, `App.axaml.cs`, `BackupViewModel.cs`, `RecoverViewModel.cs`, `ScanSessionViewModel.cs`,
  `RecoveryProgress.cs` (takes a logger), and their tests

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| When a recovery counts as completed | When the file is rebuilt | It is the one step a save and the phone's check have in common, and the one that has a verdict |
| Where the line is written | In the shared `RecoveryProgress` | Both apps, once |

## Deviations & follow-ups

- Two older lines name an imported image when reading it fails. That is a scan's name, not the recovered file's; left as is.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1068 passed**, 0 failed. Fix cycles used: 0.
- The tests compare the whole line, so nothing else can slip into it.

## Documentation sweep

- Nothing stale: the README says that the phone app *keeps* no log, which stays true.
