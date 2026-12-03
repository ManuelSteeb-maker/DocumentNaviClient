# Semantic Versioning Release Flow

This document describes the label-driven semantic versioning release flow implemented for this repository.

## Overview

The repository follows a structured release process with semantic versioning labels to control version bumping when merging from `develop` to `master`.

## Labels

Two labels control version bumping:

- **`semver:patch`** — Bump patch version (e.g., 2.0.0 → 2.0.1)
- **`semver:feature`** — Bump minor version and reset patch (e.g., 2.0.1 → 2.1.0)

## Workflow: Develop PR (`pr-develop.yml`)

When opening a PR targeting the `develop` branch:

1. **Semver Label Validation** (job: `validate-semver-label`)
   - Requires exactly **one** semver label: `semver:patch` or `semver:feature`
   - Runs on: PR opened, reopened, synchronized, labeled, unlabeled, or ready for review
   - Fails if no label or multiple labels are present
   - Must pass before auto-merge is enabled

2. **Standard Validation** (job: `validate`)
   - Runs build, tests, and coverage collection
   - Uses prerelease packages (version `2.*-*`) for validation
   - Must pass before auto-merge is enabled

3. **Auto-Merge** (job: `enable-auto-merge`)
   - Automatically merges the PR into `develop` once both validation jobs pass
   - Only applies to internal PRs (`head.repo.full_name == repository`)

## Workflow: Develop Prerelease (`develop-pre-release.yml`)

When code is pushed to the `develop` branch:

1. **Validation** — Validates code with prerelease packages
2. **Version Computation** — Reads the merged PR's semver label
   - Defaults to `semver:patch` if no label is found
   - Computes prerelease version: `<major>.<nextMinor/Patch>-pre.<yyyymmdd>.<run_number>`
3. **Build & Publish** — Builds, publishes Docker images, and creates prerelease Git tag

## Workflow: Master Release (`master-release.yml`)

When code is pushed to `master` (via nightly sync from `develop`):

1. **Version Computation**
   - Scans all commits since the latest stable release tag
   - Finds all PRs that target `develop` and were merged after that tag
   - Reads semver labels from those develop PRs
   - **Defaults to `semver:patch` for any PR without a label** (no errors thrown)
   - Selects the highest bump (`semver:feature` > `semver:patch`)
   - Computes stable release version

2. **Build & Release**
   - Builds the solution with the computed version
   - Publishes Docker images
   - Creates stable Git tag and GitHub Release

## Workflow: Master PR (`pr-master.yml`)

When a PR targets `master`:

1. **Non-Develop Check** — Closes any PR not from `develop` branch
2. **Validation** (only for develop → master PRs)
   - Runs standard validation with stable packages
   - **No semver label requirement** (labels are read from develop PRs, not the master PR)
3. **Auto-Merge** — Automatically merges once validation passes

## Workflow: Nightly Sync (`nightly-develop-to-master.yml`)

Nightly automation:

1. Checks if `develop` has commits ahead of `master`
2. Creates or updates a PR from `develop` to `master`
3. Auto-merges the PR (triggering the `master-release.yml` workflow)

## Version Calculation Example

Assuming:
- Current stable release: `v2.0.5`
- Merged develop PRs since v2.0.5:
  - PR #21: `semver:feature`
  - PR #22: `semver:patch` (or no label, defaults to patch)
  - PR #23: `semver:feature`

**Highest bump:** `semver:feature` (found in PR #21 and #23)

**Result:** Next version = `2.1.0` (minor bumped, patch reset to 0)

## Key Rules

✅ **Develop PRs** require exactly one semver label  
✅ **Master PRs** have no label requirements  
✅ **Version bumping** happens automatically when master is updated  
✅ **Missing labels** in develop PRs default to `semver:patch` during release  
✅ **Highest bump wins** — if any develop PR is `semver:feature`, the release bumps minor  
✅ **Nightly sync** is fully automated — no manual intervention needed

## Version Prefix

The major version is defined in `Directory.Build.props`:

```xml
<VersionPrefix>2</VersionPrefix>
```

Release workflows read this value to filter and compute the correct version.
