# FEATURE-DD13 — Release 1.7.0

**Status:** DONE
**Type:** FEATURE
**Branch:** `feature/feature-dd13-release-1-7-0`
**Run:** feature/2026-12-31-packages-review-rail

## Objective

The repository is ready to be released as **1.7.0**: 1.6.0 with the minor incremented and the patch kept.

## Context & constraints

- One version for everything: `Directory.Build.props`, mirrored by `app.manifest`. The Android `versionCode` (10700) and the MSI derive from it.
- FEATURE-1F24 (1.6.0) is the template.

## Steps

1. `Directory.Build.props` → 1.7.0, `app.manifest` → 1.7.0.0.
2. `RELEASENOTES.md`: a `## 1.7.0` section in 1.6.0's shape, stating only what the code does, with what is still unproven on a phone.
3. `README.md`: the *What's new* callout and the names of the artifacts.
4. Release build and suite, a trial publish outside the repository, a check for vulnerable packages, and the runbook for the maintainer.

## Acceptance criteria

- No stale 1.6.0 where the current version is meant.
- `versionCode` 10700, `versionName` 1.7.0, file version 1.7.0.0.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Merging into `develop` and `main`, the tag, pushing, the GitHub release and the signed artifacts.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Version | **1.7.0** | x.(y+1).z of 1.6.0 | 1.6.1; 2.0.0 |
| Merge and tag | Left to the maintainer, as commands | The run's rules forbid both, and this spec, unlike 1.6.0's, does not name them | Merging and tagging locally |
