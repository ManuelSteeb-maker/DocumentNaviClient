# UI-09 Optional Cases and Document Relationships

## Scope
UI-09 introduces a dedicated optional workflow surface for Story #126 (Epic #117) to handle cases and document relationships outside the core extraction review page.

Implemented goals:
- Separate relationship/record review from `DocumentReview`.
- Provide dedicated navigation entry points from optional workflow and documents row detail.
- Keep Story 150 contract behavior and non-accounting boundary explicit.

## Routes
- `/crm/documents/cases-relationships`
- `/crm/documents/cases-relationships/{DocumentId:guid}`

## Implemented UI changes

### 1) New dedicated page
- Added `DocumentCasesRelationships.razor` + code-behind.
- Added name-based document search and selection.
- Loads selected document context via existing relationship/record endpoints.
- Provides compact relationship visualization plus actionable tables for accessibility.
- Supports confirm/reject review actions for:
  - Proposed document relationships
  - Proposed related records

### 2) Entry points
- Added link from `DocumentWorkflowOptional` to the dedicated UI09 page.
- Added link from `DocumentRowDetail` to the dedicated UI09 page (shown when optional workflow eligibility is met).

### 3) Review page separation
- Removed embedded relationships/records panel from `DocumentReview`.
- Replaced with handoff link to dedicated cases/relationships page.

## API endpoints used
- `GET api/DocumentRelationships/endpoint/{kind}/{id}`
- `GET api/DocumentRelationships/documents/{id}/records`
- `POST api/DocumentRelationships/{id}/review`
- `POST api/DocumentRelationships/records/{id}/review`

## Story 150 contract alignment
- Reuses typed enums and DTO contracts for relationships/records.
- Preserves row-version based review behavior.
- Keeps explicit accounting boundary:
  - relationships/cases/records are not ledger postings.
  - reminders do not create duplicate invoices/expenses.

## Tests
Added/updated component tests:
- `DocumentCasesRelationships.razorTests.cs` (new)
- `DocumentWorkflowOptional.razorTests.cs` (updated for new handoff link)
- `DocumentRowDetailTests.cs` (updated for new link visibility)

Focused test run result: **27/27 passed**.

## Build validation
- `TestUI/TestUI.csproj` build: passed.
- `Tests/RazorApp.Components.Tests/RazorApp.Components.Tests.csproj` build: passed.

## Notes
This document complements the implementation summary:
- `Docs/Epic_Frontend_Steps/STORY-126-IMPLEMENTATION-SUMMARY.md`
