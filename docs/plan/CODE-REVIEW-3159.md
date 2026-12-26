# CODE-REVIEW-3159 — [Medium] One shared UI library

**Status:** IN PROGRESS
**Type:** CODE-REVIEW (2 phases)
**Branch:** `review/code-review-3159-phaseNN-<slug>` (one per phase)
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The UI types both apps need exist once, in a library both reference.

## Finding

**SOLID-02 — [Medium] Desktop and Recover each carry their own copy of the same UI types** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — seven types exist twice and differ only by namespace, comments and a few resource names (8 to 37 differing lines each); `FindBrush` exists three times. A fix to the save path or the hash-mismatch dialog has to be made in both apps, and EXC-03 already has to be.

*Rule* — review-standards `reference/solid.md` §Open/closed (*Copy-pasted variants*); dotnet-di-design ("one generic, parameterized implementation over copy-pasted variants").

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/ViewModels/StatusMessage.cs:17`
- `src/Enigma.HardCopy.Recover/ViewModels/StatusMessage.cs:13`
- `src/Enigma.HardCopy.Desktop/ViewModels/MessageSeverity.cs:11`
- `src/Enigma.HardCopy.Recover/ViewModels/MessageSeverity.cs:11`
- `src/Enigma.HardCopy.Desktop/Services/ISaveTarget.cs:13`
- `src/Enigma.HardCopy.Recover/Services/ISaveTarget.cs:14`
- `src/Enigma.HardCopy.Desktop/Services/StorageProviderSaveTarget.cs:12`
- `src/Enigma.HardCopy.Recover/Services/StorageProviderSaveTarget.cs:12`
- `src/Enigma.HardCopy.Desktop/Services/INotificationService.cs:14`
- `src/Enigma.HardCopy.Recover/Services/INotificationService.cs:13`
- `src/Enigma.HardCopy.Desktop/Services/NotificationService.cs:26`
- `src/Enigma.HardCopy.Recover/Services/NotificationService.cs:20`
- `src/Enigma.HardCopy.Desktop/Services/ConfirmationService.cs:27`
- `src/Enigma.HardCopy.Recover/Services/ConfirmationService.cs:26`
- `src/Enigma.HardCopy.Desktop/Services/ErrorDialog.cs:156-159`

## Context & constraints

- The four notification titles and the six unverified-save strings are identical in both `.resx` files. Only the start-over / new-session question differs.
- `NotificationService` in the Desktop ends in `.Forget()`, which belongs to the safety net, so the net has to move with it. EXC-02 needs it there too.
- Types that reach a container or another assembly become `public`; the rest stay `internal` with `InternalsVisibleTo` for the tests.

## PHASE01 — Library, save target and safety net

**Status:** DONE
**Branch:** `review/code-review-3159-phase01-ui-library`

### Steps

1. `src/Enigma.HardCopy.UI` (`net10.0`; Avalonia and `Enigma.Avalonia.Desktop`, no desktop backend) and `tests/Enigma.HardCopy.UI.UnitTests`, both in the `.slnx`.
2. Move `StatusMessage`, `MessageSeverity`, `ISaveTarget` (with `Location`), `StorageProviderSaveTarget`, and `FindBrush` as `ThemeBrushes.Find`.
3. Move the safety net's platform-neutral half: `UnhandledExceptionHooks`, `UnhandledErrorPolicy`, `UnhandledErrorReporter`, `IErrorDialog`, `IUnhandledErrorReporter`, `TaskExtensions`. `ErrorDialog` stays in the Desktop.
4. Move their tests along.

### Acceptance criteria

- Neither app declares any of the moved types; both build against the library, the Android head included.
- The moved tests pass unchanged apart from namespaces.

## PHASE02 — Notifications and confirmations

**Status:** TODO
**Branch:** `review/code-review-3159-phase02-notifications`

### Steps

1. Move `INotificationService` and `NotificationService`, with the notification titles, into the library's own `Strings.resx`.
2. One `IConfirmationService` with `ConfirmUnverifiedSaveAsync` and `ConfirmDiscardAsync`; what differs between the apps (title, body, buttons, icon) comes in a `DiscardQuestion` each app registers.
3. Remove the duplicated resources and services from both apps; update registrations and test doubles.

### Acceptance criteria

- `FindBrush`, `NotificationService` and `ConfirmationService` each exist once.
- Both apps show the same titles, texts and buttons as before.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- The recovery flow itself (SOLID-01).
- `OutcomeMessages`: its wording differs on purpose between the two apps.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Name of the library | `Enigma.HardCopy.UI` | Says what it is; follows the existing project names | `.Shared`, `.Common`, which say nothing |
| Safety net | Moved here rather than in EXC-02 | `NotificationService` depends on `Forget()` | Leaving `_ =` in the shared copy, which would lose the Desktop's net |
| Strings that differ | A record each app registers | The wording belongs to the app | Two subclasses; resource keys passed as strings |
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
