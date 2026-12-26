# CODE-REVIEW-977E — [Low] Tokens on UI-service interfaces

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-977e-ui-service-tokens`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

Every public asynchronous UI service takes a `CancellationToken`.

## Finding

**ASYNC-02 — [Low] The UI-service interfaces declare no `CancellationToken` (divergence)** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — every dialog, picker and overlay method is a public async API without a token; consistent, and harmless while a dialog cannot be dismissed from code, but it is the house rule and it blocks closing a dialog at shutdown.

*Rule* — dotnet-async *CancellationToken*; review-standards *Severities* (consistent divergence).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/Services/IFileDialogService.cs:19`
- `src/Enigma.HardCopy.Desktop/Services/IFileDialogService.cs:23`
- `src/Enigma.HardCopy.Desktop/Services/IFileDialogService.cs:28`
- `src/Enigma.HardCopy.Desktop/Services/IFileDialogService.cs:33`
- `src/Enigma.HardCopy.Desktop/Services/IConfirmationService.cs:22`
- `src/Enigma.HardCopy.Desktop/Services/IConfirmationService.cs:26`
- `src/Enigma.HardCopy.Desktop/Services/IAboutDialogService.cs:15`
- `src/Enigma.HardCopy.Desktop/Services/IProgressOverlay.cs:31`
- `src/Enigma.HardCopy.Desktop/Services/IProgressOverlay.cs:44`
- `src/Enigma.HardCopy.Desktop/Services/IErrorDialog.cs:32`
- `src/Enigma.HardCopy.Recover/Services/IRecoveredFileSaver.cs:16`
- `src/Enigma.HardCopy.Recover/Services/IConfirmationService.cs:17`
- `src/Enigma.HardCopy.Recover/Services/IConfirmationService.cs:21`

## Context & constraints

- `Enigma.Avalonia.Desktop` 1.3.0's dialogs, pickers and overlay take no token.
- The remarks of `IFileDialogService` argue against one and become wrong.

## Steps

1. Add `CancellationToken cancellationToken = default` last to each method of the finding, on the interfaces as they are after SOLID-02 and SOLID-01.
2. Honour it: throw before showing when already cancelled; close an open content dialog through `HideAsync` when it is cancelled.
3. Update the remarks, the doubles and the tests.

## Acceptance criteria

- Every method in the finding has the parameter, and a cancelled token shows nothing.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Closing a system file picker from code: the platform does not allow it.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
