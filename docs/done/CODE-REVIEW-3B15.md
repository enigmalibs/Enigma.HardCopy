# CODE-REVIEW-3B15 — [Medium] Undo a mistyped index or total

**Item:** CODE-REVIEW-3B15 — SEC-03 of `docs/review/2026-12-26-solution.md`
**Branch:** `review/code-review-3b15-undo-mistyped-header`
**Run:** review/2026-12-26-solution-review-fixes

## Summary

A slip in a code's number or total no longer costs the whole recovery.

- **Total:** `RecoverySession` keeps the verified codes in one group per claimed total. The largest group is the
  recovery, and the first one stays on a tie. A code outside it is reported as `Conflict` and kept, so it counts as soon
  as its group leads.
- **Index:** when two different codes claim one index, the first stays held and the other waits.
  `RecoveryStatus.ConflictingIndexes` lists the open cases; `ReplaceHeld` and `KeepHeld` settle them. A file that
  verifies settles all of them.
- **Desktop page:** a panel asks which of the two codes to use. The log says so when the total changes, because codes that
  were in are missing again.

## Files/modules touched

- Modified: `RecoverySession`, `RecoveryStatus`, `AddCodeOutcome` (Core); `RecoverViewModel`, `RecoverView.axaml` and the
  strings (Desktop); `README.md`; the session's and the page's tests, `BackupFixtures`

## Decisions taken at build time

| Question | Chosen | Why |
|---|---|---|
| Several rivals for one index | The last one waits | It is the one the user just typed |
| A total that changes | A warning in the log | Codes that go missing again would look like a bug |
| Text of the conflict message | "damaged or mistyped" (Desktop) | It now covers both causes; nothing is typed on the phone |

## Deviations & follow-ups

- A second metadata code whose bytes are no metadata block is now `Malformed`; it was a `Conflict` before.
- A backup of an empty file has one code only. If its total is mistyped first, one vote stands against one, and *Start
  over* is still the way out.
- The panel was compiled and its bindings are checked, but nobody has looked at it on a screen yet. CODE-REVIEW-4E76
  loads the views in tests.

## Build/test evidence

- Baseline: see `docs/done/CODE-REVIEW-0C84.md`.
- 0 warnings, 0 errors, Android head included; **948 passed**, 0 failed. Fix cycles used: 0.
- 10 new tests: a wrong total first, a wrong index replaced and kept, the metadata block, no conflict, a verified file, and
  the same cases on the page. Each acceptance criterion has one.

## Documentation sweep

- `README.md`, *By typing the codes*: a paragraph on what happens after a slip.
