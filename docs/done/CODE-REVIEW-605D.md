# CODE-REVIEW-605D — Pass the test token in fixtures

**Item:** CODE-REVIEW-605D — TEST-03 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-605d-fixture-test-token`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Every fixture that encodes a backup passes the test's cancellation token, so a cancelled or timed-out run stops encoding.

The view tests run on Avalonia's own thread, where xunit's context was not visible and the token would have been one that is
never cancelled. The headless fixture now takes the test's context along.

## Files/modules touched

- Modified: `BackupFixtures.cs` (desktop, phone), `RecoveryFixtures.cs` (UI), `HeadlessAvaloniaFixture.cs` and its tests

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A third fixture, added by this run, with the same omission | Fixed too | The criterion is "no call in the test projects" |

## Deviations & follow-ups

- None.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- A scan of every `EncodeAsync(…)` call in the test projects found three without a token before, and none after.
- 0 warnings, 0 errors, Android head included; **1032 passed**, 0 failed. Fix cycles used: 0.

## Documentation sweep

- Nothing stale.
