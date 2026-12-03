# UI 06 — Extraction-run comparison, provenance, and concurrency-safe review history

## Story
- Story: [UI 06] Add extraction-run comparison, provenance and concurrency-safe review history (#123)
- Parent epic: #117
- Dependencies referenced in implementation:
  - UI 01 (#118) for versioned extraction contracts/capabilities
  - UI 05 (#122) for evidence-first review integration
  - TestServices Story 141 and 146 contracts for accepted/current targets, provenance metadata, and additive review history fields

## Outcome delivered
Reprocessing is now inspectable in the review surface. Reviewers can compare run outputs, inspect provenance metadata with explicit unknown labels, and keep local drafts protected from live-update overwrite.

## Implemented scope

### 1) Current/accepted/historical run selectors
Implemented in `TestUI/Components/Pages/Crm/DocumentAi/DocumentReview.razor.cs` and rendered in `DocumentReview.razor`.

- Added selector state for:
  - primary run (default `current`)
  - compared run (default `accepted`)
- Added run option composition for:
  - current extraction
  - accepted extraction (`target=Accepted`)
  - historical extractions (resolved from extraction chain via `previousExtractionId` + `extractionId` reads)
- Added selector change handlers with:
  - lazy loading for selected historical runs
  - option reconciliation so compared run cannot equal primary run

### 2) Focused field-diff view
Implemented in `DocumentReview.razor.cs` and displayed in new comparison tab in `DocumentReview.razor`.

- Added diff model with kinds:
  - Added
  - Changed
  - Missing
- Diff built from flattened field maps keyed by stable identity (`Path`, fallback `FieldKey`, fallback `Id`)
- Comparison panel displays:
  - diff type
  - field label/key
  - base value
  - compared value
  - source-content-version boundary reference for the compared pair

### 3) Provenance expansion
Updated provenance panel in `DocumentReview.razor`.

- Displays run/provenance metadata from extraction contract where available:
  - provider
  - routing reason
  - run number
  - extraction timestamp
  - model id
  - API version
  - deployment name
  - prompt version
  - schema/taxonomy/configuration versions
  - source content version
- Explicit unknown provenance handling:
  - run option carries `UnknownProvenance`
  - UI renders explicit warning chip for unknown/migrated provenance (`Documents.Review.Provenance.Unknown`)

### 4) Concurrency-safe dirty draft behavior
Hardened refresh behavior in `DocumentReview.razor.cs`.

- Hub refresh now:
  - does **not** reload extraction when draft is dirty
  - sets explicit stale-remote-update message (`Documents.Review.DraftStaleRemoteUpdate`)
  - records remote update timestamp (`lastRemoteUpdateAt`)
- Manual refresh continues to require discard confirmation and records remote update time when reload occurs
- Actions area now surfaces stale-draft remote-update warning with timestamp

## Endpoints and contracts used

- `GET api/Documents/{documentId}/extraction` (current)
- `GET api/Documents/{documentId}/extraction?target=Accepted` (accepted)
- `GET api/Documents/{documentId}/extraction?extractionId={id}` (historical by extraction id)
- Existing history endpoint retained:
  - `GET api/Documents/{documentId}/extraction/history`

No new backend endpoint dependency was introduced in UI implementation.

## Tests updated

Updated `Tests/RazorApp.Components.Tests/TestUI/Components/Pages/Crm/DocumentReviewTests.cs` with UI06-focused coverage:

- accepted-run target load + selector rendering
- comparison output for changed field + source boundary visibility
- explicit unknown provenance label
- hub refresh with dirty draft preserves local state and surfaces stale warning

Also adjusted query matcher expressions to expression-tree-compatible Moq checks.

## Validation

- Build:
  - `Tests/RazorApp.Components.Tests/RazorApp.Components.Tests.csproj` — successful
- Targeted tests:
  - `DocumentReviewTests` — **97 passed, 0 failed**

## Notes / boundaries

- Localization uses `LanguageService` keys only; no locale JSON changes.
- Existing authorization and tenant-scoped request flow were preserved.
- Existing review/code-behind/provider patterns were followed.
- Async/cancellable patterns and disposable subscriptions remain intact.
