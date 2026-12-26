# CODE-REVIEW-3B15 — [Medium] Undo a mistyped index or total

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-3b15-undo-mistyped-header`
**Run:** review/2026-12-26-solution-review-fixes

## Objective

One mistyped header no longer forces the user to start the recovery over.

## Finding

**SEC-03 — [Medium] A mistyped index or total that still parses poisons the session until Start over** (`docs/review/2026-12-26-solution.md`)

*Why it matters* — index and total are outside the CRC, and the first code to claim an index or a total wins. A typed code with a wrong total, when it is the first, makes every correct code a `Conflict`; a wrong index stores the chunk in another chunk's place, the real code for that place is then refused for good, and the recovery ends in a hash mismatch nothing but starting over can clear. Typing codes by hand is exactly the path for damaged printouts, where such slips happen.

*Rule* — review-standards *Severities* (a bug with user-visible impact, rare and recoverable); `reference/security.md` §Deserialisation and parsing (an unauthenticated field decides state).

Locations, at `174706b`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Core/RecoverySession.cs:129-132`
- `src/Enigma.HardCopy.Core/RecoverySession.cs:250-255`

## Context & constraints

- Index and total are outside the CRC; the first code to claim either wins today.
- Codes are typed on the Desktop only. The phone reads them with the camera, where the QR code's own error correction covers the header.

## Steps

1. `RecoverySession` keeps verified codes grouped by the total they claim. The group with the most codes is the recovery; on a tie, the one seen first. A code outside the leading group is reported as `Conflict` and kept.
2. For a second, different code at an index already held, the session remembers the newcomer and offers `ReplaceHeld(index)` and `KeepHeld(index)`; `RecoveryStatus` lists the open conflicts.
3. Desktop recovery page: while a conflict is open, a panel names the code and offers *Use the new code* and *Keep the first one*.
4. Tests next to `AddCode_ADifferentChunkTotal_IsAConflict`: a wrong total first, then correct codes, completes and verifies; a wrong index is replaced and the recovery verifies; ViewModel tests for both choices.

## Acceptance criteria

- Wrong total typed first, then every correct code: the session completes and the hash verifies.
- Wrong index typed first: after *Use the new code* and typing the displaced code again, the hash verifies.
- Without a choice, the held chunk stays, as today.

The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- A mistyped backup ID: a majority rule there could switch backups on a stray page.
- A conflict panel on the phone, where nothing is typed.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Which total is believed | The one most codes agree on | No single code can decide it, and no code has to be offered twice | Provisional until a second code agrees, which drops the codes refused in between |
| Replacing a chunk | An explicit choice on the page | The review asks for it, and the app cannot know which code is right | Newest wins; trying combinations against the hash |
| Item shape | One item for this finding | The request asks for a roadmap item per issue, with its severity in the title | One item with 30 phases, the house default for a review |
