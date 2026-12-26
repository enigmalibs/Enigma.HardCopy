# CODE-REVIEW-977E — Tokens on UI-service interfaces

**Item:** CODE-REVIEW-977E — ASYNC-02 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-977e-ui-service-tokens`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

Every asynchronous method of the UI services takes a `CancellationToken` as its last, optional parameter: the pickers, the
questions, the About and error dialogs, the progress card, and the shared save of a recovered file.

| What | A cancelled token | A cancellation while it is open |
|---|---|---|
| Question, About, error dialog | nothing is shown | the dialog is closed |
| File picker | nothing is shown | no effect: no platform lets a program close it |
| Progress card | the card is not raised, the work does not start | taking the card down is never cancelled |

Cancelling always ends in an `OperationCanceledException`, so it cannot be mistaken for the user's answer.

## Files/modules touched

- Created: `ContentDialogExtensions.cs` (UI), `ErrorDialogTests.cs`
- Modified: the interfaces `IFileDialogService`, `IAboutDialogService`, `IProgressOverlay`, `IPageInteraction`,
  `IConfirmationService`, `IUserInteraction`, `IErrorDialog`, `IRecoveredFileSaver`, their implementations, test doubles and
  tests; `RecoveredFileWriter.cs`, `ScanSessionViewModel.cs`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Closing a dialog from code | One extension of the library's dialog service | Three dialogs need it, and all of them share one host |
| A cancellation that comes after the user has answered | It does not touch the next dialog | The host may already show another question |
| A cancelled save of a recovered file | Ends without a message or a log line | It is not a failed save |

## Deviations & follow-ups

- Only the phone's *New session* has a token to pass on so far. Closing dialogs at shutdown is now possible, but not wired:
  the finding asks for the parameter, and the window's closing takes its dialogs along.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **1080 passed**, 0 failed. Fix cycles used: 0.
- The dialog tests run against the library's own `ContentDialog`.

## Documentation sweep

- `IFileDialogService`'s remarks argued against a token; they now say what one does.
