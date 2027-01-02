# FEATURE-ADDB — Text fields as Enigma editors

**Status:** DONE
**Type:** FEATURE
**Run:** feature/2027-01-02-enigma-shell-window

## Objective

The text fields of the desktop app are editors of Enigma.Avalonia.Desktop where that makes sense, and work as text fields should.

## Context & constraints

- The app has two text boxes. The codes pasted on the recovery page go into a `MultiLineTextEditor` already. The details of an unexpected error are a read-only `TextBox`.
- The library's `MultiLineTextEditor` puts its frame in a `StackPanel`, so the frame takes the height its text asks for. Under a `MaxHeight` it is cut instead of scrolling.
- The library's editors have no context menu, unlike the `TextBox` of the Fluent theme. Pasting is what the code box is for.

## Steps

1. Measure the code box with more text than it can show.
2. Bound the frame rather than the control, so that the text scrolls and the button stays in view.
3. Give the editors the context menu a text box has.
4. Tests for both, and for the error details staying as they are.

## Acceptance criteria

- With a long paste, the end of the text can be scrolled to, and the button under it is in view.
- A right click offers cut, copy and paste.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- A change to the library itself.
- The Android app, which has no text field.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The error details | They stay a `TextBox` | Read-only and unwrapped, with both scroll bars: a part to copy, not a field. The library's editor hides its horizontal scroll bar and does not scroll within a limited height | `MultiLineTextEditor` |
| The context menu | The Fluent theme's own, by a style | The one every text box has | A menu of our own |
