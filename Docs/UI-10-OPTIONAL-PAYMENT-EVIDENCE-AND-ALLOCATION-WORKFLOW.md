# UI-10 Optional Payment Evidence and Allocation Workflow

## Scope
UI-10 introduces the optional payment evidence and allocation workflow for Story #127 (Epic #117) on top of the dedicated optional cases/relationships area.

Implemented goals:
- Move payment evidence and allocation operations out of `DocumentReview`.
- Keep review page payment tab as a handoff to optional workflow pages.
- Reuse Story 149 optional payment/allocation contracts and lifecycle constraints.

## Routes
- `/crm/documents/cases-relationships`
- `/crm/documents/cases-relationships/{DocumentId:guid}`
- Review handoff from `/crm/documents/review/{DocumentId:guid}` to optional workflow pages

## Implemented UI changes

### 1) Dedicated optional payment workflow on cases/relationships page
- Extended `DocumentCasesRelationships.razor` + code-behind with payment and allocation controls.
- Added payment loading and creation/retry actions for selected document context.
- Added allocation proposal and review actions (confirm/reject).
- Added payment evidence and allocation detail rendering with guardrails for mismatch/overpayment indicators.

### 2) Review-page separation
- Replaced embedded payment allocation editor content in `DocumentReview` with handoff content.
- Added/kept navigation handoff to `/crm/documents/cases-relationships/{DocumentId}`.

### 3) Optional workflow lifecycle behavior
- Payment data loading is relationship-driven by document endpoint links.
- Allocation operations remain explicit and version-aware.
- Optional workflow remains non-authoritative for accounting settlement semantics.

## API endpoints used
- `GET api/DocumentRelationships/endpoint/{kind}/{id}`
- `GET api/DocumentPayments/{id}`
- `POST api/DocumentPayments`
- `GET api/DocumentPayments/{id}/allocations`
- `POST api/DocumentPayments/{id}/allocations`
- `GET api/DocumentPayments/allocations/{id}`
- `POST api/DocumentPayments/allocations/{id}/review`

## Story 149 contract alignment
- Uses the optional payment/allocation lifecycle as downstream workflow support.
- Keeps idempotency and row-version review semantics in workflow actions.
- Preserves non-ledger/non-settlement boundary in UI behavior.

## Tests
Added/updated component tests:
- `DocumentCasesRelationships.razorTests.cs`
  - `PaymentWorkflow_LoadsEvidenceAndAllocationsForSelectedDocument`
  - `ReviewPaymentTab_RendersHandoffWithoutEmbeddedPaymentEditor`

Focused test run result:
- `DocumentCasesRelationshipsRazorTests`: **6/6 passed**.

## Build validation
- Components test run for the impacted suite passed for UI10 coverage.

## Notes
This document complements the implementation summary:
- `Docs/Epic_Frontend_Steps/STORY-127-IMPLEMENTATION-SUMMARY.md`
