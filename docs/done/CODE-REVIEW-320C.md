# CODE-REVIEW-320C — [Medium] Last-resort handlers in Recover

**Item:** CODE-REVIEW-320C — EXC-02 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-320c-recover-safety-net`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

An exception nothing else handles no longer closes the phone app without a word.

- **Hooks:** the head installs the shared process-wide hooks before Avalonia starts, and reports what
  `AndroidEnvironment.UnhandledExceptionRaiser` raises. `App` adds the dispatcher hook and attaches the reporter once
  the container exists.
- **`ErrorBanner`:** the phone's `IErrorDialog`. It publishes one error in the info bar, saying that the app is still
  running and the codes are kept. An error that comes before a view is on screen waits for one.
- **Level:** the shared reporter now logs what ends the process as `Critical`, in both apps.

The shared policy applies on the phone too, so the same error is not shown again within a minute.

## Files/modules touched

- Created: `src/Enigma.HardCopy.Recover/Services/ErrorBanner.cs`,
  `tests/Enigma.HardCopy.Recover.UnitTests/Services/ErrorBannerTests.cs`
- Modified: `src/Enigma.HardCopy.Recover/{App.axaml.cs,Enigma.HardCopy.Recover.csproj}`, its registrations and strings,
  `src/Enigma.HardCopy.Recover.Android/AndroidApp.cs`, `src/Enigma.HardCopy.UI/Services/{UnhandledErrorReporter,UnhandledExceptionHooks}.cs`,
  `src/Enigma.HardCopy.UI/Enigma.HardCopy.UI.csproj`, and the reporter and registration tests

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| What the banner says | A fixed sentence, no exception text | CODE-REVIEW-7C8D removes exception texts from what users read; adding one here would undo that |
| When the banner is available | Once a view is attached | A banner published before that would be lost |

## Deviations & follow-ups

- `Critical` for errors that end the process is also half of LOG-01, so CODE-REVIEW-81BE is left with the estimate.
- The phone app logs to a debugger only, by its own decision, so on a user's phone the banner is all there is to see.
- The Android raiser is compiled but not run: it needs a device.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **915 passed**, 0 failed. Fix cycles used: 0.
- 5 new tests: one banner per error, waiting for a view, no repeat, no banner when the process ends, and the
  registrations. The reporter's own test now expects `Critical`.

## Documentation sweep

- Nothing stale.
