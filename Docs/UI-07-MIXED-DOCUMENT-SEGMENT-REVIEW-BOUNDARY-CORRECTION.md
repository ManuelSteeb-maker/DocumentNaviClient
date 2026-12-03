# UI 07 — Mixed-document segment review and boundary correction

## Story
- Story: [UI 07] Review and correct mixed-document packet segments (#124)
- Parent epic: #117
- Dependencies referenced in implementation:
  - UI 01 (#118) for extraction/review contract baseline
  - UI 05 (#122) for evidence-first review integration
  - UI 06 (#123) for run comparison/provenance state integration in `DocumentReview`
  - TestServices Story 144/146 contracts for mixed-segment metadata and boundary correction behavior

## Outcome delivered
Reviewers can now inspect mixed packet segments directly in the existing `DocumentReview` flow, switch extraction context to a selected segment, and submit segment-boundary corrections with optimistic-concurrency handling while preserving the evidence-first and tenant-scoped review pattern.

## Implemented scope

### 1) Segment models and state integration
Implemented in `TestUI/Components/Pages/Crm/DocumentAi/DocumentReview.razor.cs`.

- Added segment-specific DTOs/enums used by the page state:
  - `DocumentSegmentStatus`
  - `DocumentSegmentOverlapState`
  - `ReadDocumentSegmentDto`
  - `ReadDocumentSegmentsResultDto`
  - `ReadDocumentSegmentReviewEventDto`
  - `ReadDocumentSegmentBoundaryDto`
  - `ReadDocumentSegmentBoundaryVersionDto`
  - `ReviewDocumentSegmentBoundaryDto`
- Added segment state fields for:
  - segment list/result and selection
  - segment history
  - loading/busy/error feedback
  - editable boundary draft (`start`, `end`, `comment`)
- Wired reset/clear behavior so segment state is cleared alongside document state changes.

### 2) Segment-aware extraction switching
Implemented in `DocumentReview.razor.cs` with UI controls in `DocumentReview.razor`.

- Added segment loading during document load.
- Added segment selection handler that keeps the current-document flow intact while switching extraction context for selected segment.
- Implemented extraction reads with the selected segment filter using current document id + segment id query.
- Preserved existing run selector/comparison behavior while segment switching is active.

### 3) Boundary correction flow with conflict handling
Implemented in `DocumentReview.razor.cs`.

- Added boundary draft validation (`start <= end`) and save guard conditions.
- Added save action to submit boundary correction requests with row-version based optimistic concurrency.
- Added conflict-path handling that:
  - shows explicit reload prompt error key
  - refreshes selected segment and segment history to latest state
- Added draft reset helpers to keep editor state consistent after load/save.

### 4) Segment review UI strip/editor and warnings
Implemented in `DocumentReview.razor` with styles in `DocumentReview.razor.css`.

- Added segment strip panel with:
  - original-document chip
  - per-segment chips
  - selected-segment visual state
- Added selected-segment editor area with:
  - status and overlap indicators
  - boundary range and warning surfaces
  - editable start/end/comment fields
  - reset/save actions
  - compact segment history preview
- Added segment loading and error alerts.
- Added unresolved-segment warning visibility when applicable.

### 5) Regression coverage updates
Updated `Tests/RazorApp.Components.Tests/TestUI/Components/Pages/Crm/DocumentReviewTests.cs`.

- Added UI07-focused tests for:
  - segment strip visibility with original + segment entries
  - invalid boundary range preventing save
  - boundary conflict error and reload behavior
  - empty segment result preserving single-document flow
- Adjusted one UI06 comparison assertion to align with current comparison rendering behavior after run-label surface changes.

## Endpoints and contracts used

- `GET api/Documents/{documentId}/segments`
- `GET api/Documents/{documentId}/segments/history`
- `GET api/Documents/{documentId}/extraction?segmentId={segmentId}`
- `PUT api/DocumentSegments/{segmentId}/boundary`

Implementation follows additive contract usage and keeps existing review request patterns intact.

## Validation

- Build/test project validation performed during implementation.
- Targeted `DocumentReview` component test stabilization completed.
- Final status confirmed in-session by user: **all tests pass**.

## Notes / boundaries

- Localization remains key-based via `LanguageService`; no locale JSON updates.
- Existing authorization and tenant isolation boundaries were preserved.
- Original evidence-first review flow remains the base path; segment handling is integrated into the same page surface.
- Async/cancellable patterns and existing disposal/subscription patterns were kept.
