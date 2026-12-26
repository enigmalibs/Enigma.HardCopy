# CODE-REVIEW-2376 — [High] Contain camera & picker failures

**Item:** CODE-REVIEW-2376 — EXC-01 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-2376-contain-camera-failures`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

A camera or a save picker that throws no longer strands the phone app or ends its process.

- **Starting the camera:** whatever the scanner throws is logged and shown as "no camera could be started", and the
  page is ready again. A start that was called off returns to ready without a message.
- **Saving:** the picker is now inside the same `try` as the write, so a failure of either is one error in the info bar
  and the save can be retried.
- **`CameraXScanner`:** the activity check, the permission request and the binding share one `try`, which catches .NET
  exceptions as well as Java's and still lets a cancellation through.

The codes read so far survive all of these.

## Files/modules touched

- Modified:
  - `src/Enigma.HardCopy.Recover/ViewModels/ScanSessionViewModel.cs`
  - `src/Enigma.HardCopy.Recover.Android/CameraXScanner.cs`
  - `tests/Enigma.HardCopy.Recover.UnitTests/ScanSessionViewModelTests.cs`, `TestDoubles/{FakeCameraScanner,FakeRecoveredFileSaver}.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A cancellation while saving | Reported like any other failure | No token is passed on this path, so a cancellation is the provider giving up, and the user should hear of it |

## Deviations & follow-ups

- The change to `CameraXScanner` is compiled but not run: it needs a device, and the suite has none.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **903 passed**, 0 failed. Fix cycles used: 0.
- 3 new tests: a camera that throws on resume keeps the codes and starts on retry; a start that is called off; a picker
  that throws, then saves on retry.

## Documentation sweep

- Nothing stale.
