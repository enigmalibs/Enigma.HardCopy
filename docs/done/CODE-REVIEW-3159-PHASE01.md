# CODE-REVIEW-3159-PHASE01 — Library, save target and safety net

**Item:** CODE-REVIEW-3159 — SOLID-02 of `docs/review/2026-12-26-solution.md`, first phase
**Branch:** `review/code-review-3159-phase01-ui-library`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

`src/Enigma.HardCopy.UI` now holds what both apps had a copy of, or need a copy of soon.

- **Merged:** `StatusMessage`, `MessageSeverity`, `ISaveTarget`, `StorageProviderSaveTarget`, and the three `FindBrush`
  methods as `ThemeBrushes.Find`.
- **Moved from the Desktop:** the platform-neutral half of the safety net, which is the hooks, the policy, the batch, the
  reporter and their interfaces. `ErrorDialog` and its view stay in the Desktop.
- **Tests:** `tests/Enigma.HardCopy.UI.UnitTests` took the moved types' tests, unchanged apart from namespaces.

Neither app behaves differently.

## Files/modules touched

- Created: `src/Enigma.HardCopy.UI/`, `tests/Enigma.HardCopy.UI.UnitTests/`, `tests/Enigma.HardCopy.TestSupport/`
- Deleted: the originals in both apps, and the tests and doubles that moved
- Modified: `Enigma.HardCopy.slnx`, `Directory.Packages.props`, the projects of both apps and their tests, and the
  usings of every file that names a moved type

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| `RecordingLogger`, needed by two test projects after the split | A `TestSupport` library, started here with that one class | Copying it would add the duplication this item removes |
| `Location` on the phone's save target | Kept on the shared interface | One interface; the phone simply does not show it |
| `UnhandledErrorBatch.Add` | Stays internal, visible to the Desktop's tests | Only the policy should add to a batch on screen |
| Logging dependency | `Microsoft.Extensions.Logging.Abstractions` 10.0.14, pinned centrally | The reporter logs; the version is the one both apps already resolved |

## Deviations & follow-ups

- `TestSupport` was planned for CODE-REVIEW-7620, which now extends it instead of creating it.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **903 passed**, 0 failed: the same tests as before. Fix cycles used: 1.
- A separate documentation build found no `cref` broken by the move.

## Documentation sweep

- `README.md`, *Project layout*: the new library, and what `tests/` covers.
