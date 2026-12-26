# CODE-REVIEW-CD3E — Two caches with an end

**Item:** CODE-REVIEW-CD3E — PERF-02 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-cd3e-bound-caches`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Neither of the two collections grows for as long as the app runs any more.

- **Errors already seen:** closing the error dialog forgets every error that may be shown again anyway, after one minute.
- **Codes already handled on the phone:** the session remembers a SHA-256 of each code instead of its text, and forgets the
  refused ones when the camera stops.

The second one changes what a user notices: a code that was refused before a pause is reported again after it. An accepted code
still ticks only once per session.

## Files/modules touched

- Modified: `UnhandledErrorPolicy.cs`, `ScanSessionViewModel.cs`, `UnhandledErrorPolicyTests.cs`,
  `ScanSessionViewModelTests.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| The same code under another spelling | Remembered like an accepted one | Nothing is wrong with it, so there is nothing to repeat |

## Deviations & follow-ups

- While the camera runs, the list of refused codes still grows with each different QR code in view, by 64 characters each.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1091 passed**, 0 failed. Fix cycles used: 0.
- Three rules broken on purpose, each caught: errors never forgotten, refused codes never forgotten, accepted ones forgotten.

## Documentation sweep

- Nothing stale.
