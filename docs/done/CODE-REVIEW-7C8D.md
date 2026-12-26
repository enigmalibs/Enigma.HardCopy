# CODE-REVIEW-7C8D — Friendly failure messages

**Item:** CODE-REVIEW-7C8D — EXC-04 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-7c8d-friendly-failures`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

A file that cannot be read or written is explained in the apps' own words: access denied, disk full, no longer there, in use
by another program, or an unexpected error. The system's text, with its paths, stays in the log.

## Files/modules touched

- Created: `src/Enigma.HardCopy.UI/FailureMessages.cs`, `FailureMessagesTests.cs`
- Modified: `UiStrings` (five texts), `BackupViewModel.cs`, `RecoverViewModel.cs`, `RecoveredFileWriter.cs`, the two apps'
  `Strings`, and the tests that expected the raw text

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The estimate that cannot be laid out | A text without a reason: choose another density | Its reason came from an argument check, not from a file |

## Deviations & follow-ups

- The dialog for unhandled errors still shows the exception's text under *Details*: it is there to be copied into a report.
- Anything outside the four known cases now reads "an unexpected error occurred", which says less than the raw text did.
  The log has the rest.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1062 passed**, 0 failed. Fix cycles used: 1 (one more
  test expected the raw text).
- The disk-full, in-use, not-found and denied cases are provoked for real on Linux (`/dev/full`, a file opened twice, …).
  The Windows codes are only constructed; they were not provoked on a Windows machine.
- No `ex.Message` is left in a `StatusMessage` or a page's text.

## Documentation sweep

- Nothing stale.
