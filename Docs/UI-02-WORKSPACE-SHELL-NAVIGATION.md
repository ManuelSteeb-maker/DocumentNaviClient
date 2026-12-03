# UI 02 Workspace Shell and Persistent Navigation

## Scope

Story #119 establishes a coherent document workspace shell in TestUI while preserving existing document/review routes and app identity.

## Implemented navigation shell

- Layout-level shell is rendered for `/crm/documents*` routes.
- Shell includes:
  - CRM breadcrumb
  - Playfair heading and subtitle
  - Four core destinations:
	- Documents (`/crm/documents`)
	- Review (`/crm/documents/review?facet=pending`)
	- Released Data (`/crm/documents/released-data`)
	- Quality & Operations (`/crm/documents/quality-operations`)
- Active destination uses border/weight/check marker so active state is not color-only.
- Review pending count badge is shown only when server-backed count is available.

## Route compatibility and deep links

- Existing canonical routes remain unchanged:
  - `/crm/documents`
  - `/crm/documents/review`
  - `/crm/documents/review/{DocumentId:guid}`
- Review internal navigation preserves query context (`facet`, `jobId`, optional `returnUrl`).

## Context persistence

- Documents page now supports query-backed workspace view state:
  - `view=documents` (default)
  - `view=extractions`
- Review entry links include encoded `returnUrl` to restore source context.
- Document row deep links to review also support optional `returnUrl`.
- Review page exposes a return action when valid `returnUrl` is present.

## Capability gating

- Released Data and Quality & Operations pages are added as core destinations with explicit capability-unavailable placeholder state.
- Authorization and permission gates remain additive UI guards; backend authorization remains authoritative.

## Notes

- No locale JSON files were updated.
- User-visible labels use `LanguageService` keys and existing missing-localization flow.
