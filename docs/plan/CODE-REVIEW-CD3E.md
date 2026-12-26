# CODE-REVIEW-CD3E — [Low] Bound the two growing caches

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-cd3e-bound-caches`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

Neither collection grows for the life of the process, and the phone holds no more code text than it needs.

## Finding

**PERF-02 — [Low] Two collections only grow** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — `_closedAt` keeps one entry per distinct error signature for the life of the process, and `_seen` keeps the full text of every distinct QR code the camera reads until the session is restarted; both are bounded by what the user does, hence Low.

*Rule* — review-standards `reference/performance.md` §Collections (*Unbounded caches*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/Services/UnhandledErrorPolicy.cs:43`
- `src/Enigma.HardCopy.Recover/ViewModels/ScanSessionViewModel.cs:58`

## Context & constraints

- An accepted code must stay known, or a held code would buzz on every frame.

## Steps

1. `UnhandledErrorPolicy._closedAt`: drop entries older than `RepeatWindow` when one is added.
2. `ScanSessionViewModel._seen`: keep a SHA-256 of each text, and forget the refused ones when the camera stops.
3. Tests for both.

## Acceptance criteria

- After the window, an old signature is gone.
- A code refused before a pause is reported again after it; an accepted one is not.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
