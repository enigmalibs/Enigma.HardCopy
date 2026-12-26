# CODE-REVIEW-4E76-PHASE02 — Headless view tests

**Item:** CODE-REVIEW-4E76 — TEST-01 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-4e76-phase02-headless-views`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Every view and window of both apps is drawn by a test over its real ViewModel, in the states that matter: a chosen file, a
conflict, a failed check, a camera that does not start, a scan from the introduction to the save button. A binding that
does not work now fails the test it happens in.

The rule "one frame at a time, and no code after the scan was stopped" moved from `CameraXScanner` to `FrameCodeReader` in the
shared project, where it is tested without a phone. `CameraPreview` has tests of its own.

## What the new tests found, fixed here

- **Images dropped between the cards of the recovery page were ignored.** The page had no background, so about a fifth of it
  (420 of 1,976 points sampled) let the pointer through to the window behind. It is now transparent instead of absent.
- The phone's page logged seven binding errors whenever it was shown before the first scan. Its bindings now say `?.`.

## Files/modules touched

- Created: `src/Enigma.HardCopy.Recover/Camera/FrameCodeReader.cs`
- Modified: `CameraXScanner.cs`, `RecoverView.axaml`, the phone's `MainView.axaml`
- Created in `tests/Enigma.HardCopy.TestSupport/`: `BindingErrorSink`, `HeadlessViewExtensions`
- Created tests: `Views/{PageViewTests,ShellViewTests}` (desktop); `TestApp`, `Views/MainViewTests`,
  `Controls/CameraPreviewTests`, `Camera/FrameCodeReaderTests` (phone)
- Modified: `HeadlessAvaloniaFixture` and its tests, `FakeCameraScanner`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Two defects the tests found, outside the finding | Fixed here | One attribute and seven bindings, and the tests cannot pass without them |
| What makes a page "drawn" | Its texts are visible, and the window has more than one colour | Compared pictures would break on every change of style |

## Deviations & follow-ups

- The headless fixture itself came with PHASE01.
- `CameraXScanner` keeps what needs a phone: permission, binding, copying the planes. It is compiled, not run.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1031 passed**, 0 failed. Fix cycles used: 1 (the two defects above made
  three of the new tests fail in the first run).
- Thirteen rules were broken on purpose in a copy of the repository; each made at least one of the new tests fail.

## Documentation sweep

- Nothing stale.
