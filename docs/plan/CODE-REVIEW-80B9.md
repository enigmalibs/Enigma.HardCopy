# CODE-REVIEW-80B9 — [Medium] Read a frame before showing it

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-80b9-read-before-preview`
**Run:** feature/2026-12-31-packages-review-rail

## Objective

A preview that fails costs no code, and one log line.

## Finding

**EXC-03 — [Medium] The preview runs before the decoder in one `try`: a preview fault costs the frame its read** (`docs/review/2026-12-31-solution.md`)

*Why it matters* — `Analyze` raises `FrameAvailable` and only then offers the frame to the reader, inside one `try`. `CameraPreview.OnFrameAvailable` rethrows whatever the YUV conversion throws, so a frame the preview cannot convert is never decoded, although decoding needs only the Y plane. On a device whose frame layout trips the converter's validation on every frame, the phone shows no preview and reads no code, and the only trace is one `LogError` per frame, thirty times a second.

*Rule* — review-standards `reference/exceptions.md` §Catch blocks (catch too wide); `reference/logging.md` §Hot paths and cost (logging per tick).

Locations, at `bd3052c`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Recover.Android/CameraXScanner.cs:203-204`
- `src/Enigma.HardCopy.Recover.Android/CameraXScanner.cs:206-211`
- `src/Enigma.HardCopy.Recover/Controls/CameraPreview.cs:145-150`

## Context & constraints

- The Android head has no tests, so the rule moves where it can be tested.

## Steps

1. A class in the Recover project takes a frame: the reader first, then the preview in its own `try`.
2. A preview failure is logged once per start.
3. `CameraXScanner` only copies the planes and hands them over. Tests for both rules.

## Acceptance criteria

- With a preview that always throws, every code is still read, and the log has one line per start.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Where the rule lives | In the shared project | It is the only place a test can reach | In `CameraXScanner`, untested |
| Item shape | One item for this finding | The spec asks for a roadmap item per issue, with its severity in the title | One item with 13 phases, the house default for a review |
