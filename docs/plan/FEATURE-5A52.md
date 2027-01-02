# FEATURE-5A52 — Release 1.8.0

**Status:** DONE
**Type:** FEATURE
**Run:** feature/2027-01-02-enigma-shell-window

## Objective

The repository is ready to be released as **1.8.0**: 1.7.0 with the minor raised and the patch kept.

## Context & constraints

- One version for everything: `Directory.Build.props`, mirrored by `app.manifest`. The Android `versionCode` (10800) and the MSI derive from it.
- FEATURE-DD13 (1.7.0) is the template.
- The tag `1.7.0` is checked first: what `develop` has beyond it belongs in these notes.

## Steps

1. `Directory.Build.props` → 1.8.0, `app.manifest` → 1.8.0.0.
2. `RELEASENOTES.md`: a `## 1.8.0` section in 1.7.0's shape, stating only what the code does, with what has not been tried.
3. `README.md`: the *What's new* callout and the names of the artifacts.
4. Release build and suite, a trial publish outside the repository, a check for vulnerable packages, and the runbook for the maintainer.

## Acceptance criteria

- No stale 1.7.0 where the current version is meant.
- `versionCode` 10800, `versionName` 1.8.0, file version 1.8.0.0.
- The build has no warning beyond the run's baseline, and the whole suite passes.

## Out of scope

- Merging into `develop` and `main`, the tag, pushing, the GitHub release and the signed artifacts.

## Decisions taken autonomously

| Question | Chosen | Why | Alternatives rejected |
|---|---|---|---|
| Version | **1.8.0** | x.(y+1).z of 1.7.0 | 1.7.1; 2.0.0 |
| Other packages | Left as they are | 1.7.0 brought every package to its latest two days ago, and the spec names one | A refresh of all |
| Merge and tag | Left to the maintainer, as commands | The run's rules forbid both | Merging and tagging locally |
