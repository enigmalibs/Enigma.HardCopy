# CODE-REVIEW-D78C — [Medium] Notice a lost camera

**Status:** DONE
**Type:** CODE-REVIEW
**Branch:** `review/code-review-d78c-notice-lost-camera`
**Run:** feature/2026-12-31-packages-review-rail

## Objective

The page says so when the camera stops, and a recreated activity gets its camera back.

## Finding

**EXC-04 — [Medium] A camera lost after it started is never noticed: the page keeps saying it is scanning** (`docs/review/2026-12-31-solution.md`)

*Why it matters* — `_running` and the ViewModel's `Scanning` state are set once, when the binding succeeds, and nothing observes the camera afterwards. CameraX unbinds a use case when the activity it is bound to is destroyed, and the activity is recreated on every configuration change the attribute does not list: font or display size, locale, a keyboard being attached. After that the new view shows an empty preview above "Stop scanning", `StartAsync` would answer `Started` without rebinding, and no message appears; the same holds when another app takes the camera or the camera fails. The user has to guess that Stop then Start brings it back. The permission request has the same tie: its answer is awaited on the activity instance that asked, so an activity replaced while the system dialog is open leaves the page in `Starting`, where no button works. Not reproduced here: it needs a device.

*Rule* — review-standards `reference/exceptions.md` §Async and cancellation (exceptions lost); dotnet-async *General rules*.

Locations, at `bd3052c`; earlier items of the run may have moved them:

- `src/Enigma.HardCopy.Recover.Android/CameraXScanner.cs:96-99`
- `src/Enigma.HardCopy.Recover.Android/CameraXScanner.cs:120-121`
- `src/Enigma.HardCopy.Recover.Android/CameraXScanner.cs:131-132`
- `src/Enigma.HardCopy.Recover.Android/MainActivity.cs:29-33`
- `src/Enigma.HardCopy.Recover.Android/CameraXScanner.cs:306-314`

## Context & constraints

- Not reproduced: it needs a device. What the ViewModel does is tested; the CameraX side is built and reviewed only.

## Steps

1. `ICameraScanner.CameraLost`, raised on the UI thread; the ViewModel stops, returns to *Ready* and explains, and the codes stay.
2. `ActivityTracker` reports a new activity; a running scanner binds to it again, and reports a loss when that fails.
3. Observe `CameraInfo.CameraState`; an error that CameraX does not recover from by itself is a loss.
4. A permission request whose activity is destroyed ends as cancelled.

## Acceptance criteria

- After a loss the page shows *Ready* with a camera problem and every code read so far, and scanning can start again.
- No state is left in which no button works.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| A camera another app takes for a moment | Leave it to CameraX | It reopens the camera by itself; a message would only flicker | Reporting every closed state |
| Item shape | One item for this finding | The spec asks for a roadmap item per issue, with its severity in the title | One item with 13 phases, the house default for a review |
