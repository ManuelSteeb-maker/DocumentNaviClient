# UI-11 Build Quality and Operations Dashboards

## Scope
UI-11 implements the quality and operations dashboard surface for Story #128 (Epic #117) on the existing quality-and-operations page.

Implemented goals:
- Keep **Offline Benchmark** and **Live Operations** as explicit, separate modes.
- Render truthful metrics with missing-vs-zero distinctions and denominator visibility.
- Show release-gate/readiness status from backend policy snapshots without recalculating policy in UI.
- Provide pipeline/error drill-down with permission-safe document actions.
- Persist dashboard filter state in user settings.

## Route
- `/crm/documents/quality-operations`

## Implemented UI changes

### 1) Mode split and filter panel
- Added mode controls for:
  - Offline Benchmark
  - Live Operations
- Added filter controls for:
  - dataset version
  - pipeline version
  - model version
  - configuration version
  - cohort key
  - UTC time range
  - provider
- Added explicit refresh/apply action.

### 2) Truthful metric cards
- Added benchmark metric card rendering with:
  - value (when measured)
  - numerator/denominator
  - metric state indicators
- Added missing-data rendering path using `Documents.QualityOperations.NotMeasured`.
- Preserved distinction between observed zero and not measured/unavailable states.

### 3) Family comparison and compatibility warnings
- Added per-family table (state/sample size/precision/recall).
- Added warning rendering for incompatible/limited comparisons.

### 4) Release gates and sign-off visibility
- Added release gate panel using `GET /api/DocumentRelease/readiness`.
- Explicitly renders failed/pending/passed statuses with semantic visuals.
- Keeps server decision authoritative; frontend only displays state.

### 5) Pipeline and error drill-down
- Added pipeline/event table based on `GET /api/DocumentOperations/pipeline-events`.
- Includes step/state/attempt/error/duration and permission-safe action behavior.
- Document action appears only when `canOpenDocument` and document id are present.

### 6) Persisted user settings
- Added persisted filter/view state in user settings key:
  - `Documents.QualityOperations.SavedView`
- Uses:
  - `GET /api/UserSettingCqrs/GetByAppUserIdAndSettingName`
  - `POST /api/UserSetting`
  - `PUT /api/UserSetting/{id}`

## Backend contracts used
From `Docs/Epic_Frontend_Steps/FRONTEND-CONTRACT-UPDATE-STORY-128.md`:
- `GET /api/Documents/extraction/metrics`
- `GET /api/DocumentRelease/readiness`
- `GET /api/DocumentBenchmark/runs`
- `GET /api/DocumentBenchmark/dashboard`
- `GET /api/DocumentOperations/dashboard`
- `GET /api/DocumentOperations/pipeline-events`

## Validation
Focused validation completed:
- Components build:
  - `Tests/RazorApp.Components.Tests/RazorApp.Components.Tests.csproj` — passed
- New UI11 tests:
  - `DocumentQualityOperationsRazorTests` — **7/7 passed**
- Interaction regression:
  - `TestUIRazorPagesInteractionTests` — **25/25 passed**

## Notes
- User-visible text uses `LanguageService` keys (no locale JSON edits).
- No policy/threshold computation was moved client-side.
- No financial reporting semantics were added; benchmark and operations remain separate dashboard modes.
