# CODE-REVIEW-320C — [Medium] Last-resort handlers in Recover

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-320c-recover-safety-net`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

An exception nothing else handles in the phone app is logged and shown, instead of closing the app without a word.

## Finding

**EXC-02 — [Medium] The Recover app registers no last-resort handler** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — none of `AppDomain.CurrentDomain.UnhandledException`, `TaskScheduler.UnobservedTaskException` or `Dispatcher.UIThread.UnhandledException` is hooked, and the only log sink is the Debug provider: any exception reaching the dispatcher (EXC-01, the `OutOfMemoryException` of SEC-01) closes the app without a word and leaves no trace, where the Desktop app shows a dialog and carries on.

*Rule* — review-standards `reference/exceptions.md` §Global handlers (*No last-resort handler*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Recover/App.axaml.cs:58-91`
- `src/Enigma.HardCopy.Recover.Android/AndroidApp.cs:29-35`

## Context & constraints

- The Desktop's hooks and reporter are in the shared library since SOLID-02.
- The phone app has one info bar and no error dialog.

## Steps

1. An `IErrorDialog` for the phone that publishes the batch as one error through `INotificationService`.
2. `App.OnFrameworkInitializationCompleted`: install the process and dispatcher hooks, register the reporter, attach it once the container exists.
3. `AndroidApp`: `AndroidEnvironment.UnhandledExceptionRaiser` reports through the same hooks.
4. Log what ends the process at `Critical`.
5. Tests: the dialog adapter, the registrations, and the reporter over the adapter.

## Acceptance criteria

- An exception on the dispatcher publishes one error and is marked handled.
- The container resolves the reporter, and the head's raiser hook compiles into the Android build.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- A crash file on the phone: the app promises to keep nothing.
- Verifying the raiser on a device.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| How the error is shown | One error in the info bar | It is what the review asks for, and the phone has no details view | Porting the Desktop's dialog and its view |
| `AndroidEnvironment` raiser | Report, and leave `Handled` as it is | The runtime is about to end the process, and pretending otherwise leaves it in an unknown state | `Handled = true` |
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
