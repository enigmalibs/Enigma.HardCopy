# CODE-REVIEW-4E76-PHASE01 — Adapter tests

**Item:** CODE-REVIEW-4E76 — TEST-01 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-4e76-phase01-adapter-tests`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

The adapters between the ViewModels and the control library have tests of their own: the save target, the picked file, both
file pickers, the confirmations, the notifications, the progress overlay, the About dialog and the theme.

Most of them create controls, so the tests run Avalonia without a screen: `HeadlessAvaloniaFixture<TApplication>`, one
platform and one UI thread per test process.

## Files/modules touched

- Created in `tests/Enigma.HardCopy.TestSupport/`: `HeadlessAvaloniaFixture`, `FakeContentDialogService`,
  `FakeLibraryFileDialogService`
- Created in the UI tests: `TestApp`, `HeadlessAvaloniaFixtureTests`, `TestDoubles/FakeInfoBarService`,
  `Services/{ConfirmationServiceTests,NotificationServiceTests}`
- Created in the desktop tests: `TestApp`, `TestDoubles/FakeOverlayService`,
  `Services/{AboutDialogServiceTests,ProgressOverlayTests,StorageProviderFileDialogServiceTests,ThemeServiceTests}`
- Created in the recovery app's tests: `Services/StorageProviderRecoveredFileSaverTests`
- Modified: `Directory.Packages.props`, two test projects' files, `StorageProviderSaveTargetTests`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| When the headless platform arrives | In this phase, not in PHASE02 | A dialog, a card and an icon cannot be created without it |
| How it is shared | One fixture for the whole assembly | It starts before the first test, so no other test can become the UI thread |
| The desktop application under test | A subclass that starts no host | The styles are wanted; the host's console and signal handlers are not |

## Deviations & follow-ups

- `Avalonia.Headless` and `Avalonia.Skia` join the Avalonia group in `Directory.Packages.props` and move with it.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1005 passed**, 0 failed. Fix cycles used: 0.
- Ten rules were broken on purpose in a copy of the repository, at least one per adapter: each made its test fail.

## Documentation sweep

- Nothing stale.
