# UI 04 Truthful Per-document Processing, Batch Progress and Recovery Actions

## Scope implemented

Story #121 was implemented by extending `Documents` and `DocumentRowDetail` with additive, capability-aware processing observability behavior.

This implementation keeps existing boundaries:
- existing `JobUpdatePanel` / `DocumentScanNotifications` transport is reused,
- no new competing notification channel is introduced,
- persisted state remains authoritative,
- unavailable backend capabilities are shown explicitly, not faked.

## Implemented behavior

### 1) Story-145 batch snapshot integration

Added additive DTO models for resilient batch status snapshots:
- `ReadDocumentBatchStatusDto`
- `ReadDocumentBatchItemStatusDto`

`Documents` now reads:
- `GET /api/DocumentBatch/{jobId}/status`

on scan state updates and maps per-item status into page state.

### 2) Truthful per-document row visibility

Documents grid processing column now keeps the existing processing chip and adds a per-row batch-outcome chip when batch item state is available.

Displayed state includes:
- item state,
- attempt/retry metadata,
- stable safe error code when present.

Successful rows remain usable even when another row fails.

### 3) Stale/out-of-order event protection

Both page-level and row-detail flows now guard state against regressions from stale/late events by checking timestamps and preserving newer state.

### 4) Recovery action transparency in row detail

`DocumentRowDetail` keeps confirmed recovery action wiring:
- retry/reprocess via existing `POST /api/Documents/scan` path (`Rescan`).

Unsupported cancel capability is shown explicitly as unavailable, with no fake success path.

### 5) Safe diagnostics

Row detail surfaces safe persisted diagnostics from failed processing-step metadata (`errorCode`, `errorMessage`) without exposing raw provider secrets or document contents.

## Backend capability notes

Used contracts:
- Existing scan trigger: `POST /api/Documents/scan`
- Story 145 additive snapshot: `GET /api/DocumentBatch/{jobId}/status`

Intentionally capability-gated/unavailable in this frontend slice:
- explicit cancel operation endpoint for scan jobs (not wired without confirmed contract)

## Validation

Updated tests:
- `Tests/RazorApp.Components.Tests/TestUI/Components/Pages/Crm/Documents.razorTests.cs`
- `Tests/RazorApp.Components.Tests/TestUI/Components/Pages/Crm/DocumentRowDetailTests.cs`

Validation run includes targeted component tests and build verification for touched areas.
