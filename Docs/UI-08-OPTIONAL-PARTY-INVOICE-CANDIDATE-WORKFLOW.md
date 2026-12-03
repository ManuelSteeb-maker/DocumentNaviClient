# UI 08 — Optional party and invoice-candidate workflow

## Story
- Story: [UI 08] Optional party and invoice-candidate workflow (#125)
- Parent epic: #117
- Dependencies referenced in implementation:
  - UI 01 (#118) contract and lifecycle baseline
  - UI 03 (#120) released-data entry context
  - UI 05 (#122) evidence-first extraction review baseline
  - UI 06 (#123) accepted/version provenance continuity
  - TestServices Story 147 (party identity review contracts)
  - TestServices Story 148 (typed invoice candidate workflow contracts)
  - TestServices Story 151 (monetary candidate/accounting boundary semantics)

## Outcome delivered
Party identity review and invoice-candidate maintenance are now separated from core extraction review into an explicit downstream workflow page reachable from released data. Extraction acceptance remains independent: accepting extraction does not automatically create, approve, or post invoice candidates.

## Implemented scope

### 1) New optional downstream workflow page
Implemented in:
- `TestUI/Components/Pages/Crm/DocumentAi/DocumentWorkflowOptional.razor`
- `TestUI/Components/Pages/Crm/DocumentAi/DocumentWorkflowOptional.razor.cs`

Delivered behavior:
- Admin-only page and route:
  - `/crm/documents/optional-workflow`
  - `/crm/documents/optional-workflow/{DocumentId:guid}`
- Wizard-style multi-step UX using existing MudBlazor/components patterns:
  - Context step (accepted extraction and lifecycle chips)
  - Party review step (proposal review and decisions)
  - Invoice-candidate step (create/reconcile/review + diagnostics)
- Uses existing authenticated provider pattern and existing DTO models.

### 2) Released-data-only entry
Implemented in:
- `TestUI/Components/Pages/Crm/DocumentAi/DocumentReleasedData.razor`

Delivered behavior:
- Added explicit navigation button from released-data context to:
  - `/crm/documents/optional-workflow/{acceptedDocumentId}`
- Keeps optional flow routed from released data (not auto-triggered by review approval).

### 3) Separation from core review surface
Implemented in:
- `TestUI/Components/Pages/Crm/DocumentAi/DocumentReview.razor`

Delivered behavior:
- Removed embedded party-matches and invoice-candidate maintenance panels from `DocumentReview` core tabs.
- Added handoff/info tab linking to optional workflow route by current document id.
- Keeps core extraction review focused and non-gating for downstream financial workflow.

### 4) Party identity workflow details
Implemented in `DocumentWorkflowOptional.razor.cs`:
- `GET api/DocumentParties/document/{documentId}` to load candidates.
- Confirm/reject decision submission via:
  - `POST api/DocumentParties/document/{documentId}/decision`
- Explicit “no match” action represented as reject decision with localized no-match comment.
- UI preserves proposal semantics and displays evidence/conflict/duplicate diagnostics.

### 5) Invoice-candidate workflow details
Implemented in `DocumentWorkflowOptional.razor.cs`:
- Read candidates:
  - `GET api/DocumentInvoiceCandidates/document/{documentId}`
- Create/retry candidate:
  - `POST api/DocumentInvoiceCandidates/document/{documentId}`
- Explicit source reconciliation:
  - `POST api/DocumentInvoiceCandidates/document/{documentId}/reconcile/{rowVersion}`
- Review/correction:
  - `PUT api/DocumentInvoiceCandidates/document/{documentId}/review`
- UI renders reason codes, line items, tax breakdown, and source reconciliation warning.

## Lifecycle separation preserved
UI shows independent lifecycle states as separate signals:
- extraction accepted
- business readiness
- invoice-candidate approval

These remain distinct and are not collapsed into a single status.

## Boundaries and rules preserved
- Localization uses `LanguageService` keys only (no locale JSON edits).
- Authorization remains admin/tenant scoped through existing provider flow.
- Financial validation/matching remains backend-owned; UI only renders backend diagnostics.
- Existing evidence-first extraction review remains independently useful for non-financial documents.

## Tests updated
Added:
- `Tests/RazorApp.Components.Tests/TestUI/Components/Pages/Crm/DocumentWorkflowOptional.razorTests.cs`
  - metadata/route/authorization coverage
  - accepted + party + candidate load path coverage
  - explicit no-match decision submission coverage

Updated:
- `Tests/RazorApp.Components.Tests/TestUI/Components/Pages/Crm/DocumentReleasedData.razorTests.cs`
  - verifies optional workflow navigation includes selected document id

## Validation
- Build:
  - `Tests/RazorApp.Components.Tests/RazorApp.Components.Tests.csproj` — successful
- Focused tests:
  - `DocumentWorkflowOptionalRazorTests` — 5 passed, 0 failed
  - `DocumentReleasedDataRazorTests` — 4 passed, 0 failed
