# UI 01 Backend Follow-up Dependencies

## Purpose

This file records backend dependencies identified during story #118 that block complete production integration for the evidence-first workspace.

These follow-ups are explicit dependencies and cannot be closed by frontend fixtures or mock data.

## Dependency list

| ID | Required capability | Why needed by frontend | Expected owner | Status | Blocking scope |
|---|---|---|---|---|---|
| UI01-BE-001 | Cross-document accepted-data query API (category-independent) | "Freigegebene Daten" requires searching accepted values across all categories, not only per-document extraction detail/current list. | TestServices | Open | Core released-data view |
| UI01-BE-002 | Accepted-data query support for nested/repeated fields and typed filters (address, tax ID, IBAN, amount+currency) | UI 01 acceptance criteria require field-level filtering/sorting/paging on accepted evidence, including repeated/nested values. | TestServices | Open | Core released-data view |
| UI01-BE-003 | Deterministic sorting contract with stable tie-breaks and nullable-field sort semantics | Frontend must provide stable paging/filter behavior without implicit client-side reordering. | TestServices | Open | Operational overview + released-data search |
| UI01-BE-004 | Paging envelope and error contract normalization for accepted-data operations | Distinguish unavailable, unauthorized, empty, and failed states consistently in UI. | TestServices | Open | Core views and resilience handling |
| UI01-BE-005 | Authorized export contract for accepted data (tenant + permission constrained) | UI needs explicit export support with truthful authorization/unavailable behavior. | TestServices + IAM | Open | Released-data workflows |
| UI01-BE-006 | User-scoped saved-view contract (filters/sorts/search presets) | UI needs server-backed saved views for secure multi-device/user-scoped persistence. | TestServices | Open | Overview and released-data ergonomics |
| UI01-BE-007 | Deployed verification of story 141/151 additive projections in extraction list/group responses | Frontend models additive fields; backend deployment must confirm payload availability and compatibility. | TestServices | Open | Contract confidence for core list/tree UX |
| UI01-BE-008 | Accepted-target extraction read behavior verification (`target=Accepted` + 204/no accepted) | Frontend supports accepted-target semantics; deployment behavior must be validated tenant-safely. | TestServices | Open | Review vs released-data lifecycle correctness |
| UI01-BE-009 | Quality/operations dashboard query contracts with denominators, limits, and version traceability | UI 11 depends on explicit benchmark/automation/latency/cost contracts without fabricated zeros. | TestServices | Open | Quality & operations core view |

## Non-negotiable guardrails for follow-ups

- Do not substitute current/pending data for accepted released data.
- Do not fabricate accepted values, coordinates, history, or successful outcomes.
- Keep authorization/tenant scope backend-authoritative.
- Keep processing, extraction approval, readiness, invoice approval, reconciliation, and posting as separate typed states.
- Maintain CRM non-authoritative accounting boundary.

## Verification checklist once backend follow-up is delivered

1. Confirm deployed endpoint/contract (not fixture-only) in integration environment.
2. Validate tenant authorization behavior (authorized/unauthorized/forbidden).
3. Validate accepted vs current/reopened semantics with representative data.
4. Validate nullable/missing fields, unknown values, and empty collections remain distinguishable.
5. Re-run frontend deserialization, component, and integration tests for updated payloads.
