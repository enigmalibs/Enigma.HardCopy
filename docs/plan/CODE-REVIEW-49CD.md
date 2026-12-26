# CODE-REVIEW-49CD — [Medium] Split the three ViewModels

**Status:** IN PROGRESS
**Type:** CODE-REVIEW (2 phases)
**Branch:** `review/code-review-49cd-phaseNN-<slug>` (one per phase)
**Run:** review/2026-12-26-solution-review-fixes

## Objective

The recovery rules both apps share live in one class, and no ViewModel takes more than four collaborators besides its logger.

## Finding

**SOLID-01 — [Medium] Three ViewModels each carry a whole screen: 430–600 lines and five or six injected services** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — `ScanSessionViewModel` (604 lines, 6 dependencies), `RecoverViewModel` (585, 5) and `BackupViewModel` (427, 6) each mix session state, progress presentation, the save flow, dialogs and notifications; the two recovery ViewModels also repeat the same status projection, `SetUnverified` and `SaveAsync` flow, so every change to the recovery rules is made twice.

*Rule* — review-standards `reference/solid.md` §Single responsibility (*God class*, *Over-injection*); dotnet-di-design (over-injection); `reference/style.md` §Usings and files (*Oversized files*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Recover/ViewModels/ScanSessionViewModel.cs:45`
- `src/Enigma.HardCopy.Recover/ViewModels/ScanSessionViewModel.cs:72-78`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:41`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:73-78`
- `src/Enigma.HardCopy.Desktop/ViewModels/BackupViewModel.cs:41`
- `src/Enigma.HardCopy.Desktop/ViewModels/BackupViewModel.cs:69-75`

## Context & constraints

- Both recovery ViewModels repeat the status projection, `SetUnverified` and the save flow.
- The shared library may reference Core from here on.

## PHASE01 — Shared recovery presentation

**Status:** DONE
**Branch:** `review/code-review-49cd-phase01-recovery-presentation`

### Steps

1. `RecoveryProgress` in the UI library: owns the `RecoverySession`, its status snapshot and the unverified result, and exposes backup ID, file name, size, expected hash, codes, missing codes and progress.
2. `RecoveredFileWriter` in the UI library: the picker, the write and the message for a verified or an unverified file.
3. Move `IndexRanges` there; both ViewModels compose the two classes and the views bind through them.
4. Unit tests for both classes; the ViewModel tests keep covering the behaviour through the pages.

### Acceptance criteria

- Neither ViewModel computes progress, missing text or the save flow.
- Both apps count the metadata code in their progress, and list missing codes as ranges.

## PHASE02 — One interaction facade

**Status:** TODO
**Branch:** `review/code-review-49cd-phase02-interaction-facade`

### Steps

1. `IUserInteraction`: overlay, notifications and confirmations behind one interface, over the existing services.
2. `BackupViewModel` and `RecoverViewModel` take it instead of the separate services; `ScanSessionViewModel` takes the notifications and confirmations through the same facade.
3. Move the backup's encode-compose pair behind one service, so the page asks for a PDF.
4. Update registrations, doubles and constructor tests.

### Acceptance criteria

- Each of the three constructors takes at most four collaborators and a logger.
- Every existing shell test (one card, one notification per outcome) still passes.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Changing what either page shows, apart from the two unified texts.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Two ways to list missing codes | Ranges, in both apps | One rule; `1, 3–17` says more than twelve numbers and a count | A formatting option per app |
| Two progress rules | The phone's: the metadata code counts | The file cannot be rebuilt without it, so 100 % without it is untrue | The Desktop's; a switch |
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
