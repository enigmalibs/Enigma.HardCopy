# CODE-REVIEW-3C44 — [Medium] Cancel the import and the read

**Item:** CODE-REVIEW-3C44 — ASYNC-01 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-3c44-cancel-import-read`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Importing scans and reading the file to back up offer *Cancel*, and every token at hand is passed on.

- **Import:** the token is checked before each image and goes to its read and its decode. What was read stays, and the
  message says how many images that was.
- **Read:** cancelling leaves the file chosen before in place.
- **Phone:** the commands that start the camera hand their token to the scanner, and the CameraX scanner stops waiting for
  its provider when it is cancelled.
- **Final writes** take `CancellationToken.None`, with the reason next to each.

## Files/modules touched

- Modified: `BackupViewModel`, `RecoverViewModel`, the strings (Desktop); `ScanSessionViewModel` (Recover);
  `CameraXScanner` (Android); the two shell test classes, `ScanSessionViewModelTests`, `FakePickedFile`, `FakeCameraScanner`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| A decode that has started | Runs to its end and its codes count | The barcode reader takes no token, and the codes are good |

## Deviations & follow-ups

- Nothing on the phone cancels the start of the camera yet; the token is there for whoever does.
- Cancelling during a decode has no test: a test cannot hit that moment reliably.
- The `CameraXScanner` change is compiled, not run: it needs a device.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **950 passed**, 0 failed. Fix cycles used: 0.
- 2 new tests: a cancelled import of three images and a cancelled read. Two tests that asserted there was no way out now
  assert the *Cancel* command, and the one for a start that is called off cancels it for real.

## Documentation sweep

- Nothing stale.
