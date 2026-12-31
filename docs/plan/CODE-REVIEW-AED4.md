# CODE-REVIEW-AED4 — [Low] A token for AssembleAsync

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-aed4-assemble-token`
**Run:** feature/2026-12-31-packages-review-rail

## Objective

A caller can give up a rebuild before it starts.

## Finding

**ASYNC-01 — [Low] `RecoveryProgress.AssembleAsync` takes no `CancellationToken`** (`docs/review/2026-12-31-solution.md`)

*Why it matters* — It is the one public async method in the solution without a token. Both recovery pages await it behind a busy state with no way out. The rebuild is bounded today, so it costs only a wait, but a caller cannot abandon it, and `Task.Run` starts the work even when the page is closing.

*Rule* — dotnet-async *CancellationToken*.

Locations, at `bd3052c`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.UI/Recovery/RecoveryProgress.cs:202`

## Steps

1. `AssembleAsync(CancellationToken cancellationToken = default)`, passed to `Task.Run`.
2. Pass the command's token where there is one. A test with a cancelled token.

## Acceptance criteria

- A cancelled call never starts, and changes nothing.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Cancelling a rebuild that runs: it is over in a moment.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The spec asks for a roadmap item per issue, with its severity in the title | One item with 13 phases, the house default for a review |
