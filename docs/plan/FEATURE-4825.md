# FEATURE-4825 — Enigma.Avalonia.Desktop 1.4.0

**Status:** TODO
**Type:** FEATURE
**Branch:** `feature/feature-4825-enigma-avalonia-desktop`
**Run:** feature/2026-12-31-packages-review-rail

## Objective

Both apps run on the newest release of the house control library, and nothing in them relies on what it changed.

## Context & constraints

- 1.4.0 changes behaviour without removing API: a dialog focuses its main button and a second dialog waits for the first; `Closed` is raised once per closing; buttons and cards are disabled while their command cannot execute; the last of several quick selections on the rail wins.
- It no longer brings `Enigma.Core` and `BouncyCastle.Cryptography`. The comment in `Directory.Packages.props` says it does.
- Its floors are Avalonia 12.1.4 and CommunityToolkit.Mvvm 8.4.2: what the solution has.

## Steps

1. `Directory.Packages.props`: 1.3.0 → 1.4.0; correct the comments that describe 1.3.0.
2. Go through every use of a changed behaviour: `ConfirmationService`, `ErrorDialog`, `AboutDialogService`, the rail, `SettingsCard`; correct code and comments that describe the old one.
3. Pin with a test that the safe button of the two questions is the one that has the focus: `Enter` now answers a dialog.

## Acceptance criteria

- The unverified-save and the discard dialogs open with the safe answer focused.
- No comment describes 1.3.0's behaviour as the current one.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Adopting `AccentPalette`: a new look nobody asked for.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Focus on open | Keep `FocusMainButton` at its default | The two questions already name the safe answer as the default button, so Enter lands on it | Turning it off, which keeps 1.3.0's behaviour and its missing keyboard focus |
