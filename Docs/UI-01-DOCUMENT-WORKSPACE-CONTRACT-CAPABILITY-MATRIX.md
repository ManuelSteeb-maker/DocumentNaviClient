# UI 01 Document Workspace Contract and Capability Matrix

## Purpose

This matrix is the frontend contract baseline for story #118.
It maps required operations to current frontend consumers, source contracts, and deployment confidence.

Authoritative input source for this matrix: `Docs/Epic_Frontend_Steps`.

## Availability legend

- **Deployed+Used**: consumed in current TestUI flow and expected available in deployed backend.
- **Documented-Unverified**: documented in handoff docs but deployment availability not yet verified in production environment.
- **Missing-Backend Follow-up**: required by UI roadmap, no confirmed backend contract yet.
- **Out of Scope (UI 01)**: intentionally optional/downstream and not part of core baseline delivery.

## Lifecycle and state boundaries

The frontend models the following as distinct states and does not collapse them into success:

1. Processing (`DocumentProcessingStatus`, step states)
2. Extraction review approval (`DocumentApprovalStatus`)
3. Financial readiness (`DocumentFinancialReadinessStatus` + reason codes)
4. Monetary/accounting value status (`DocumentAccountingValueStatus`, `DocumentMonetaryAggregateKind`)
5. Optional downstream financial candidate/case/payment/handoff states

## Accepted vs current extraction semantics

- `GET /api/Documents/{id}/extraction` defaults to **Current** run.
- `target=Accepted` requests accepted run details (`DocumentExtractionReadTarget`).
- Accepted-run detail does **not** imply cross-document accepted-field search is available.
- Existing extraction list endpoints continue to represent current/list views unless a dedicated accepted-data query contract is provided.

## Capability matrix

| Capability area | Endpoint / contract | Frontend consumer | Source | Availability | Owner | Notes |
|---|---|---|---|---|---|---|
| Document upload | `POST /api/Documents/upload` | `Documents.razor(.cs)` | Existing repo + README | Deployed+Used | TestServices | Existing authenticated upload flow remains unchanged. |
| Document metadata CRUD | `GET/PUT /api/Documents`, `GET /api/Documents/{id}` | `Documents.razor(.cs)` | Existing repo + README | Deployed+Used | TestServices | System-owned processing fields remain server-authoritative. |
| Document original content | `GET /api/Documents/{id}/content` | `DocumentReview.razor` + DocumentViewer | Existing repo + README | Deployed+Used | TestServices | Evidence source stays available without exposing anonymous URLs. |
| Extraction detail (current) | `GET /api/Documents/{id}/extraction` | `DocumentReview.razor.cs`, `ReadDocumentExtractionDto` | Story 140/141/146/151 docs | Deployed+Used | TestServices | DTO includes additive run/provenance/readiness/monetary metadata. |
| Extraction detail (accepted target) | `GET /api/Documents/{id}/extraction?target=Accepted` | `ReadDocumentExtractionDto`, `DocumentExtractionReadTarget` | Story 141 doc | Documented-Unverified | TestServices | UI models target enum; graceful handling needed for unavailable accepted run (`204`). |
| Extraction list | `GET /api/Documents/extraction/list` | `Documents.razor(.cs)`, `ReadDocumentExtractionListDto` | Story 140 + 151 docs | Documented-Unverified | TestServices | Additive readiness + monetary state modeled; verify server projection in deployed environment. |
| Extraction category aggregates | `GET /api/Documents/extraction/groups` | Extraction tree/explorer DTOs | Story 151 doc | Documented-Unverified | TestServices | Category aggregate reason/status fields modeled. |
| Review queue + facets | `GET /api/Documents/review/queue` | `DocumentReview.razor.cs`, `DocumentReviewQueueState` | Existing + Story 146 doc | Deployed+Used | TestServices | 404 is treated as unavailable capability (null), not synthetic zero. |
| Review neighbours | `GET /api/Documents/{id}/review/neighbours` (existing usage) | `DocumentReview.razor.cs` | Existing repo usage | Deployed+Used | TestServices | Positioning/pagination support for review workflow. |
| Review history | `GET /api/Documents/{id}/extraction/history` | `DocumentReview.razor.cs` | Story 141 doc + existing usage | Documented-Unverified | TestServices | Immutable history expected; verify deployed payload completeness. |
| Review update | `PUT /api/Documents/{id}/extraction` + rowVersion | `DocumentReview.razor.cs` | Existing usage | Deployed+Used | TestServices | Concurrency token remains required. |
| Approve / reject / confirm fields / reopen | `POST .../approve|reject|confirm-fields|reopen` | `DocumentReview.razor.cs` | Existing + Story 141 doc | Deployed+Used | TestServices | States remain distinct; reopen/pending data must not be shown as released. |
| Processing steps and failures | `ReadDocumentProcessingStepDto[]` in extraction detail | `DocumentReview.razor.cs`, documents overview | Existing DTOs | Deployed+Used | TestServices | Failure and warning are represented explicitly, not mapped to success. |
| Field evidence spans/provenance | `ReadDocumentExtractedFieldDto` (`spans`, `xmlPath`, `typedValue`, evidence metadata) | `DocumentReviewMapping`, review/evidence UI | Story 141 doc | Documented-Unverified | TestServices | Multi-span mapping added with backward-compatible legacy span fallback. |
| Unknown/ambiguous/mixed classification | `classificationOutcome`, reason code, unknown/mixed flags | Review queue and detail consumers | Story 146 doc | Deployed+Used | TestServices | Unknown/mixed remain first-class outcomes. |
| Segment references for mixed packets | `segmentId`, `segmentBoundaryVersionId` | Extraction DTO surface for UI 07 preparation | Story 151 changed-field reference | Documented-Unverified | TestServices | Typed in frontend; UI 07 interactions remain separate story scope. |
| Monetary candidate and accounting-status metadata | Extraction detail/list/group monetary fields + reason codes | Review and overview consumers | Story 151 doc | Documented-Unverified | TestServices | Candidate/accounting authority remains explicitly separated. |
| Accepted-data cross-document search (category-independent + nested/repeated + address/taxId/IBAN/amount-currency) | Dedicated accepted-data query API (not current extraction list) | Planned "Freigegebene Daten" view | Epic #117 + UI 01 acceptance criteria | Missing-Backend Follow-up | TestServices | Current contracts do not establish full accepted-field cross-document search API. |
| Combined filtering/sorting/paging with stable tie-breaks | Query contract for accepted-data and overview lists | Planned core views | UI 01 acceptance criteria | Missing-Backend Follow-up | TestServices | Must define deterministic tie-break and nullable sort behavior. |
| Export on authorized accepted data | Export contract(s) with tenant/permission guardrails | Planned released-data and quality views | UI 01 acceptance criteria + boundary record | Missing-Backend Follow-up | TestServices + IAM | Must return explicit unauthorized/unavailable states; no synthetic exports. |
| User-scoped saved views | Saved filter/view endpoints | Planned overview/released-data UX | UI 01 acceptance criteria | Missing-Backend Follow-up | TestServices | No frontend-side shadow persistence as substitute for server capability. |
| Quality/operations benchmark metrics | Dashboard query contracts with denominators/version traces | Planned quality view | Epic/UI 11 direction | Missing-Backend Follow-up | TestServices | Frontend must show unavailable, not zero/default success. |
| Optional party identity review | `/api/DocumentParties/*` | Optional downstream view/workflow | Story 147 doc | Out of Scope (UI 01) | TestServices | Kept typed and isolated from core baseline. |
| Optional invoice candidate workflow | `/api/DocumentInvoiceCandidates/*` | Optional downstream workflow | Story 148 doc | Out of Scope (UI 01) | TestServices | Not a prerequisite for core evidence-first review/released-data scope. |
| Optional document relationships/cases | Story 149/150 related contracts | Optional downstream workflow | Story 149/150 docs | Out of Scope (UI 01) | TestServices | Must remain explicitly initiated. |
| Optional payment/allocation | Story 151 optional financial workflow contracts | Optional downstream workflow | Story 151 docs | Out of Scope (UI 01) | TestServices | Same-currency and non-authoritative constraints remain backend-owned. |
| Optional external accounting handoff | Story 152 handoff/reconcile contracts | Optional downstream workflow | Story 152 docs | Out of Scope (UI 01) | TestServices | CRM remains non-authoritative posting boundary. |

## Distinguishable unavailable/unknown behavior baseline

Frontend must preserve these states distinctly:

- Missing capability/unavailable endpoint (`404` or unsupported): **unavailable**, not numeric zero.
- Unknown or legacy classification/provenance: **unknown state**, not inferred success.
- Empty collection from successful response: **empty result**, not unavailable.
- Authorization failure (`401/403`): **unauthorized**, not empty/success.
- Failed request (`5xx`/network): **error**, not fallback success.

This baseline is implemented in DTO/state handling and test coverage introduced under story #118.
