# CODE-REVIEW-22F0 — [Low] A limit of printed pages

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-22f0-page-limit`
**Run:** feature/2026-12-31-packages-review-rail

## Objective

A backup nobody would print is refused before its symbols are drawn, so memory is bounded.

## Finding

**PERF-01 — [Low] Every symbol's PNG and the whole PDF are held in memory at once** (`docs/review/2026-12-31-solution.md`)

*Why it matters* — `Compose` renders every symbol to PNG into one list, lets QuestPDF build the document in memory and returns it as one array. Memory grows with the page count. That is fine for the key files the tool is meant for, but nothing stops a backup short of the format's 99,999 chunks (about 97 MB at the default density), where the PNGs alone run past a gigabyte and generation ends in an out-of-memory error after minutes of work. The page only warns, from 20 pages on.

*Rule* — review-standards `reference/performance.md` §I/O and data access (whole file in memory).

Locations, at `bd3052c`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Core/PdfComposer.cs:76`
- `src/Enigma.HardCopy.Core/PdfComposer.cs:84-97`
- `src/Enigma.HardCopy.Core/PdfComposer.cs:78-81`
- `src/Enigma.HardCopy.Desktop/ViewModels/BackupViewModel.cs:417-418`

## Context & constraints

- The estimate assumes a file that does not compress. Refusing on it would refuse files that fit.

## Steps

1. A maximum of 500 pages beside the other limits of Core.
2. `PdfComposer` refuses above it, from the real layout, before a symbol is rendered; the page says how many pages it would take.
3. The estimate warns when the worst case is above it.
4. Measure the memory at the limit.

## Acceptance criteria

- A backup above the limit is refused with both numbers, without rendering.
- One at the limit is composed.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Streaming the symbols into the PDF.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| The maximum | 500 pages: a ream of paper, about 6 MB at the default density | Far above what the app is for, and low enough to bound memory | 100, which refuses what someone may really print; no limit |
| Where it is checked | After encoding, before rendering | Encoding is cheap and gives the real page count | On the estimate alone |
| Item shape | One item for this finding | The spec asks for a roadmap item per issue, with its severity in the title | One item with 13 phases, the house default for a review |
