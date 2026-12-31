# FEATURE-9C5A — Small icon navigation rail

**Item:** FEATURE-9C5A — Small icon navigation rail
**Branch:** `feature/feature-9c5a-small-rail`
**Run:** feature/2026-12-31-packages-review-rail

## Summary

The rail is 44 wide instead of 90 and shows 20 px icons without labels, as in Enigma.TextEditor. The pages get the width. Each
item's name is its tooltip and what a screen reader says.

## Files/modules touched

- Modified: `src/Enigma.HardCopy.Desktop/Views/MainWindow.axaml`, `ShellViewTests.cs`, `README.md`

## Deviations & follow-ups

- The tooltip is on the whole 43×40 cell. Enigma.TextEditor has it on the 22×22 icon, so the edge of a highlighted cell says
  nothing there. The style in `MainWindow.axaml` can be copied to it.

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Where the tooltip sits | On the cell | It is what highlights under the pointer |

## Build/test evidence

- Baseline: see `docs/done/FEATURE-4825.md`.
- After: 0 warnings, 0 errors, Android head included; **1189 passed**, 0 failed. Fix cycles used: 0.
- 1 test added: the rail's width, no text in it, and each item's name for a screen reader and as a tooltip, at the corner and in
  the middle of its cell. It fails with the tooltip on the icon.
- The running application on a private screen: the tooltip shows at a cell's corner, and a click opens Recover and Settings.

## Documentation sweep

- `README.md`, *Getting around*: the rail shows icons, and their names on hover.
