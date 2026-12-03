# UI 03 Operational Overview and Released-Data Search

## Scope implemented

Story #120 is implemented in `Documents` and `DocumentReleasedData` with capability-aware behavior that preserves existing upload/edit/download, extraction tree, and bulk-review workflows.

This implementation follows the same boundaries as prior stories:
- no client-side fetch-all workaround,
- no fabricated released-data search coverage,
- explicit unavailable states where backend contracts are missing.

## Operational overview updates (`/crm/documents`)

### Preserved existing behavior

- Existing document upload, edit, delete, download flows remain intact.
- Existing extraction/category tree, bulk review, and reevaluation workflows remain intact.
- Existing review navigation with return-url context remains intact.

### Added operational overview interactions

- Summary cards for quick operational status visibility.
- Search/filter row with server-query composition for:
  - global search text,
  - from/to date range,
  - extraction approval status,
  - assignee scope (applied through saved view semantics).
- Saved-view selector with built-in views:
  - All,
  - My reviews,
  - Unknown & mixed,
  - Source conflicts,
  - Custom.
- Per-user saved-view persistence via existing user setting APIs:
  - `GET /api/UserSettingCqrs/GetByAppUserIdAndSettingName`
  - `POST /api/UserSetting`
  - `PUT /api/UserSetting/{id}`

### Export behavior

- Export action is capability-gated.
- UI probes export capability and avoids claiming support when unavailable.
- Export requests use current authorized filter scope and do not silently export only the visible page.
- When export capability is unavailable, the UI shows explicit unavailable state instead of a fake fallback.

## Released-data workspace updates (`/crm/documents/released-data`)

### Capability-aware workspace shell

- The page now renders a real workspace shell with explicit capability-unavailable messaging for missing cross-document accepted-data query contracts.
- This keeps navigation and user expectations aligned while preventing unsupported behavior.

### Accepted-run detail lookup (contracted path)

- Added accepted-run lookup by document id using:
  - `GET /api/Documents/{id}/extraction?target=Accepted`
- Displays accepted extraction metadata and field values (raw/normalized/typed) when available.
- Handles loading and error/unavailable states explicitly.

### Lifecycle correctness boundary

- Released-data cross-document search remains capability-gated until backend follow-up is delivered.
- No replacement with current-run list APIs.
- No inclusion of pending/rejected/reopened data as released facts.

## Backend dependency callouts (explicit)

The following dependencies remain backend-owned and are not faked in UI:

- `UI01-BE-001`: Cross-document accepted-data query API.
- `UI01-BE-002`: Nested/repeated accepted-field typed filters.
- `UI01-BE-003`: Deterministic sorting contract and tie-break semantics.
- `UI01-BE-004`: Paging/error envelope normalization for accepted-data ops.
- `UI01-BE-005`: Authorized accepted-data export contract.
- `UI01-BE-006`: Formal saved-view contract (current implementation uses existing generic user-setting endpoints for per-user persistence).

Reference documents:
- `Docs/UI-01-DOCUMENT-WORKSPACE-CONTRACT-CAPABILITY-MATRIX.md`
- `Docs/UI-01-BACKEND-FOLLOW-UP-DEPENDENCIES.md`
- `Docs/Epic_Frontend_Steps/FRONTEND-CONTRACT-UPDATE-STORY-141.md`
- `Docs/Epic_Frontend_Steps/FRONTEND-CONTRACT-UPDATE-STORY-151.md`

## Validation scope

- Component tests updated/added for UI03 behavior:
  - `Documents.razorTests` (operational query and saved-view persistence checks)
  - `DocumentReleasedData.razorTests` (auth, capability message, accepted-target lookup)
- Build/test validation remains required before completion sign-off.
