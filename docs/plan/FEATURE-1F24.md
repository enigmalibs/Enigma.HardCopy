# FEATURE-1F24 — Release 1.6.0

**Status:** IN PROGRESS
**Type:** FEATURE
**Branch:** one per phase, see below
**Run:** feature/2026-12-26-release-1-6-0

## Objective

Release **1.6.0**: 1.5.0 with the minor incremented and the patch kept at 0. It carries the 30 fixes of the code review
of 2026-12-26. The spec also asks for the local git side of the release: the work branch merged into `develop`,
`develop` merged into `main`, and a tag where `main` then is.

## Context & constraints

- **One version for everything:** `Directory.Build.props` `<Version>`, mirrored by
  `src/Enigma.HardCopy.Desktop/app.manifest` in 4-part form. The Android `versionCode` (→ 10600) and
  `packaging/windows/buildmsi.ps1` derive from it.
- The review run (`review/2026-12-26-solution-review-fixes`) is already merged into `develop` (152fdac). The work branch
  of this release is this run's branch.
- Release history: lightweight tags without a prefix, each on a `Merge branch 'develop'` commit of `main`. FEATURE-DA65
  (1.5.0) is the template.
- The house `dotnet-release` skill applies on its app branch: no pack, no push. Packages that belong to a coupled set
  move together or not at all.

## PHASE01 — Refresh the packages

**Status:** DONE
**Branch:** `feature/feature-1f24-phase01-refresh-packages`

1. In `Directory.Packages.props`: QuestPDF 2026.9.1 → 2026.9.2, QRCoder 1.8.1 → 1.10.0, `xunit.v3` with its two parts
   4.0.2 → 4.0.4.
2. Compare what is printed before and after: the QR modules of the same codes, and the pages of the same backup.
3. Correct the comments there that call Avalonia 12.1.4 the newest.

**Acceptance criteria**

- Release build without a warning, Android head included, and the whole suite green.
- The same codes give codes that decode to the same text; the pages of a backup look the same. A bump that fails this is
  reverted and recorded.
- No package has a known vulnerability.

## PHASE02 — Version, notes and README

**Status:** TODO
**Branch:** `feature/feature-1f24-phase02-version-notes`

1. `Directory.Build.props` → 1.6.0; `app.manifest` → 1.6.0.0.
2. `RELEASENOTES.md`: a top `## 1.6.0` section in 1.5.0's shape: what users notice, compatibility, for developers,
   dependencies, known limitations.
3. `README.md`: the *What's new in 1.6.0* callout, and the names of the archives, the MSI and the APK.
4. Pre-flight in Release configuration, and a trial publish of the desktop app for both platforms, outside the repository.

**Acceptance criteria**

- Release build without a warning and the whole suite green at 1.6.0; `versionCode` 10600, `versionName` 1.6.0, file
  version 1.6.0.0.
- No stale 1.5.0 where the current version is meant.
- The notes state only what the code does, limits and incompatibilities included.

## After the last phase — merge and tag

Only if both phases are `DONE`, and locally only:

1. `git switch develop && git merge --no-ff feature/2026-12-26-release-1-6-0`
2. `git switch main && git merge --no-ff develop`
3. `git tag 1.6.0` on that merge commit
4. Check: the tree of `main` equals the tree that was tested; the tag points at `main`.

## Out of scope

- Pushing, the GitHub release, and the artifacts that are given to users (archives, MSI, signed APK).
- Moving the Avalonia set, SkiaSharp 4, CameraX 1.7 or Microsoft.Extensions 11.
- `SECURITY.md` and `docs/RELEASE.md`: the repository has neither, and earlier releases did not add them.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Version | **1.6.0** | The spec's x.(y+1).z applied to 1.5.0 | 1.5.1; 2.0.0 |
| The run rules forbid writing to the starting and the default branch, and tagging; the spec asks for exactly that | Merge and tag as the spec says, locally, after everything is green | The rules are the general case; the spec names these operations for this run. All of them can be undone until they are pushed | Printing the commands only, as in earlier releases |
| Pushing | Not done | The rules forbid it and the spec does not ask for it | Pushing with the tag |
| Merge form | `--no-ff` with git's own message, lightweight tag `1.6.0` | How every earlier release was made | Fast-forward; `v1.6.0`; an annotated tag |
| Packages | The three updates that depend on nothing else; coupled sets held | The house release skill's routine release | No update; bumping parts of a set |
| Microsoft.Extensions 11.0.1 | Held at 10.0.14 | A major version of another .NET; the apps target .NET 10, the LTS | Bumping |
| Two phases | Packages first, then version and notes | The notes list what was really updated | One commit for both |
