# CODE-REVIEW-7C8D — [Low] Friendly failure messages

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-7c8d-friendly-failures`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

No message shown to the user carries a framework exception's text.

## Finding

**EXC-04 — [Low] Raw `ex.Message` in user-facing messages** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — the framework's message is English whatever the UI language, can carry a full path, and for the catch-all at `BackupViewModel.cs:349` can be any internal text.

*Rule* — review-standards `reference/exceptions.md` §UI command handlers (*Raw `ex.Message` shown*); `reference/security.md` §Data at rest and in the UI (*Error details to the user*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/ViewModels/BackupViewModel.cs:268`
- `src/Enigma.HardCopy.Desktop/ViewModels/BackupViewModel.cs:347`
- `src/Enigma.HardCopy.Desktop/ViewModels/BackupViewModel.cs:354`
- `src/Enigma.HardCopy.Desktop/ViewModels/BackupViewModel.cs:418`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:360`
- `src/Enigma.HardCopy.Desktop/ViewModels/RecoverViewModel.cs:482`
- `src/Enigma.HardCopy.Recover/ViewModels/ScanSessionViewModel.cs:529`

## Context & constraints

- The exception goes to the log at each of these places already.
- The finding's lines moved with SOLID-01; every remaining `ex.Message` in a ViewModel or shared class counts.

## Steps

1. `FailureMessages.Describe(Exception)` in the UI library: access denied, disk full, not found, in use, and unknown, from its `Strings.resx`.
2. Use it wherever a `…FailedFormat` string takes `ex.Message`.
3. Tests for each mapping, disk full on Windows and Unix codes; update the tests that expect the raw text.

## Acceptance criteria

- No `ex.Message` reaches a `StatusMessage`.
- A disk-full error reads as one on both systems.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- The Desktop's error dialog, whose details are the exception by design.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
