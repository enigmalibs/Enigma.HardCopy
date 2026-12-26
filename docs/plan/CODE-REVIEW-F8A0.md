# CODE-REVIEW-F8A0 — [Low] Rename four static fields

**Status:** TODO
**Type:** CODE-REVIEW
**Branch:** `review/code-review-f8a0-static-field-names`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

Private static fields follow the solution's `.editorconfig`.

## Finding

**STYLE-01 — [Low] Four private static fields are PascalCase, against the solution's `.editorconfig`** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — `.editorconfig:204-206` asks `_camelCase` for every private field, and the rest of the solution follows it for static ones too (`Crc32._table`, `AppSettingsStore._json`, `CameraXScanner._analysisResolution`); the rule is a suggestion, so the build stays silent.

*Rule* — review-standards `reference/style.md` §Naming (*Deviates from the solution's `.editorconfig`*).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Desktop/Services/UnhandledErrorPolicy.cs:39`
- `src/Enigma.HardCopy.Desktop/Services/UnhandledExceptionHooks.cs:34-35`
- `src/Enigma.HardCopy.Desktop/Diagnostics/ProductInformation.cs:24`

## Steps

1. `Seen`, `Gate`, `Early` and `Product` become `_seen`, `_gate`, `_early` and `_product`.

## Acceptance criteria

- No private field in `src/` is PascalCase, constants apart.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
