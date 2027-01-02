# FEATURE-ADDB — Text fields as Enigma editors

**Run:** feature/2027-01-02-enigma-shell-window

## Summary

The app has one field to type in, the codes on the recovery page, and it is the library's `MultiLineTextEditor` already. It now works as a text field should:

- **It scrolls.** A long paste made the frame as high as its text, cut it at 220 px, and put the *Add codes* button out of reach. The frame is what is limited now.
- **It wraps.** A code is one line of up to several thousand characters, and all but the first few dozen were out of sight.
- **It has a context menu:** cut, copy and paste. The library's editors have none of their own.

The details of an unexpected error stay a plain, read-only `TextBox`.

## Files/modules touched

- Modified:
  - `src/Enigma.HardCopy.Desktop/Views/RecoverView.axaml`, `App.axaml`
  - `src/Enigma.HardCopy.Desktop/Views/UnhandledErrorView.axaml` (a comment)
  - `tests/Enigma.HardCopy.Desktop.UnitTests/Views/PageViewTests.cs`
  - `docs/roadmap.md`, `docs/plan/FEATURE-ADDB.md`
- Created:
  - `docs/done/FEATURE-ADDB.md`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Codes that do not wrap, found while looking at the scrolling | Wrapped too | The same template, the same box, and one more line of style |

## Deviations & follow-ups

- All three were there before this run, with the library's 1.4.0 too.
- For Enigma.Avalonia.Desktop: `MultiLineTextEditor` should scroll within a limited height, wrap as its `TextWrapping` says, and have the context menu of a text box. The styles here can then go.
- Fix cycles used: 1 of 3. The first full run with the wrapping did not count: the computer ran out of memory, with other builds on it, and the system ended one of the test processes. The run after it is the evidence below.

## Documentation sweep

- Nothing became wrong.

## Build/test evidence

- Baseline: the run's, in `docs/done/FEATURE-E7C3-PHASE01.md`.
- **This dev:** 0 warnings, 0 errors, Android head included; **1248 passed**, 0 failed, 0 skipped.
- 3 tests added: a code of 4000 characters wraps, scrolls to its end and leaves the button in view, with and without the focus; a right click opens the menu. The scrolling and the menu failed before the change.
- Looked at in the real application, headless, with a long code and with the menu open.
