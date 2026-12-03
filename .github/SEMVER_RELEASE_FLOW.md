# Semantic Versioning Release Flow

This document describes the label-driven semantic versioning release flow implemented for this repository.

## Overview

The repository follows a structured release process with semantic versioning labels to control version bumping when merging from `develop` to `master`.

## Repository setup

- Create `develop` from `master` before enabling the scheduled promotion. Create the `semver:patch` and `semver:feature` labels.
- Under Settings > Secrets and variables > Actions, add repository secrets:
  - `USERNAME`: the GitHub account name used to access the private NuGet feed.
  - `TOKEN`: a classic personal access token with `read:packages` and access to the private GitHub Packages dependencies. Authorize SSO if required. Reuse an existing suitable token if desired.
  - `GH_MERGE_TOKEN`: a personal access token restricted to this repository with Contents and Pull requests read/write permissions. Its account must be allowed to create and merge PRs under the repository rules. A PAT is required for these operations to trigger subsequent workflows.
  - `STRYKER_DASHBOARD_API_KEY`: optional; only needed if publishing to a configured Stryker dashboard project. Without it mutation reports remain workflow artifacts.
- For Copilot cloud agent setup, add `NUGET_FEED_TOKEN` and `USERNAME` under Settings > Secrets and variables > Agents. The token needs the same package-read access as `TOKEN`. Agents secrets are separate from Actions secrets. For a manually dispatched setup workflow, make `NUGET_FEED_TOKEN` and `USERNAME` available as Actions secrets to the `copilot` environment as well, and avoid approval restrictions that prevent the job from running.
- `GITHUB_TOKEN` is supplied automatically by Actions; do not create it as a secret. The workflows request the required repository and package permissions. Ensure repository/organization Actions policy allows these permissions.
- Enable Actions, allow merge commits and auto-merge in repository settings, and configure branch rules and required checks for `develop` and `master`. The merge-token account must comply with those rules. Auto-merge only waits when a protection requirement is still pending; otherwise GitHub can merge immediately.
- Set GitHub Pages source to GitHub Actions if the optional master reporting site is wanted. Reporting and mutation jobs are informational.
- Grant this repository permission to publish its own GHCR package if an existing package with the same name already exists. Images are `ghcr.io/<owner>/documentnaviclient:develop`, `:latest`, and version tags; they must not be shared with another repository.
- The first `develop` push must come from a merged, labelled PR: direct pushes fail pre-release version computation. External fork PRs cannot access repository secrets by default.

## Labels

Two labels control version bumping:

- **`semver:patch`** — Bump patch version (e.g., 2.0.0 → 2.0.1)
- **`semver:feature`** — Bump minor version and reset patch (e.g., 2.0.1 → 2.1.0)

## Workflow: Develop PR (`pr-develop.yml`)

When opening a PR targeting the `develop` branch:

1. **Semver Label Validation** (job: `require-semver-label`)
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
   - Requires a merged PR targeting `develop` with exactly one semver label; direct pushes and missing or multiple labels fail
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

Scheduled automation runs on Mondays at 23:00 Europe/Berlin (or manually):

1. Checks if `develop` has commits ahead of `master`
2. Requires a successful pre-release run and matching tag for the current develop commit
3. Creates or updates a PR from `develop` to `master`
4. Enables auto-merge after validation (triggering the `master-release.yml` workflow)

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
