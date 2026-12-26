# CODE-REVIEW-F9BB — [Low] Drop two null-forgiving operators

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-f9bb-null-forgiving`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

No unexplained `!` is left in production code.

## Finding

**STYLE-02 — [Low] Two null-forgiving operators without a stated reason** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — both are safe (the loop's pattern guarantees an inner exception; the state object is the value passed two lines below), but neither says so, and they are the only two `!` in production code.

*Rule* — dotnet-solution-setup *csproj defaults* ("No `!` null-forgiveness without a justified, commented reason"); review-standards `reference/style.md` §Suppressions and warnings.

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/Services/UnhandledErrorPolicy.cs:180`
- `src/Enigma.HardCopy.Desktop/Services/TaskExtensions.cs:44`

## Steps

1. `UnhandledErrorPolicy.Summarise`: bind the inner exception in the pattern.
2. `TaskExtensions.Forget`: read the state with a pattern, or capture the source.

## Acceptance criteria

- No null-forgiving operator is left in `src/` without a comment.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
