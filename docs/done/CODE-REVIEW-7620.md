# CODE-REVIEW-7620 — One test-support project

**Item:** CODE-REVIEW-7620 — TEST-04 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-7620-test-support`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The fixtures and doubles that several test projects had their own copy of are in `Enigma.HardCopy.TestSupport` once: real
backups to recover, the fixed backup ID, the save target, the confirmations and the notifications.

## Files/modules touched

- Created in `tests/Enigma.HardCopy.TestSupport/`: `BackupFixtures`, `FixedBackupIdGenerator`, `FakeSaveTarget`,
  `FakeConfirmationService`, `FakeNotificationService`
- Deleted: the eleven copies in the Core, desktop and phone test projects
- Modified: `Directory.Packages.props`, two project files, `RecoveryFixtures.cs` of the UI tests, and the tests that use a
  renamed member

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Two sets of names for the same questions | `AgreeToUnverifiedSave`, `AgreeToDiscard`, `UnverifiedSaveAsks`, `DiscardAsks` | The app-specific words ("start over", "new session") do not fit both |
| The default answer | Agreed, as on the desktop | No test of the phone relied on the other one |
| How the shared fixture gets the test's token | Reference `xunit.v3.extensibility.core` | Passing it at some eighty calls would only add noise |
| Core's tests | They reference the shared project too | The plan names their copy; SkiaSharp resolves to the same 3.119.4 with and without it |

## Deviations & follow-ups

- The UI tests' own fixture, added by this run, now builds on the shared one.
- `FakeFileDialogService` (desktop) and `FakeRecoveredFileSaver` (phone) stay apart: they answer different interfaces.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1032 passed**, 0 failed: the same number as before. Fix cycles used: 0.

## Documentation sweep

- Nothing stale.
