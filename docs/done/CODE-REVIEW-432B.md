# CODE-REVIEW-432B — [Medium] Desktop host root and disposal

**Item:** CODE-REVIEW-432B — MVVM-01 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-432b-host-root-disposal`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

- **Start:** the desktop host reads its configuration from the application's own directory, whatever directory it was
  started in.
- **End:** the host is stopped *and* disposed, after the safety net is detached. Disposing writes out the console logger's
  queue and disposes the services.

Both live in `DesktopHost`, apart from `App`, so they are tested without a windowing platform.

## Files/modules touched

- Created: `src/Enigma.HardCopy.Desktop/Hosting/DesktopHost.cs`,
  `tests/Enigma.HardCopy.Desktop.UnitTests/Hosting/{DesktopHostTests,ProcessStateCollection}.cs`
- Modified: `src/Enigma.HardCopy.Desktop/App.axaml.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A stop that fails | The host is disposed all the same | The log lines about that failure are the ones worth keeping |
| Changing the working directory in a test | A collection that runs on its own | It belongs to the process, and the other tests run in parallel |

## Deviations & follow-ups

- The application was not started for this dev: the tests cover the start and the end, not the window in between.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **953 passed**, 0 failed. Fix cycles used: 0.
- 3 new tests: the content root from another directory, the built host's pages, and the order of the shutdown.

## Documentation sweep

- Nothing stale.
