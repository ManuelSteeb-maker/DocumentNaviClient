# UI 05 Evidence-first Review Extensions

## Scope implemented

Story #122 was implemented in `DocumentReview` with additive evidence-first review behavior for uncertain and structured scenarios.

Per product direction in this iteration:
- financial maintenance controls remain in `DocumentReview` for now,
- route/feature separation to optional workflows is deferred to UI 08/UI 10.

## Added review behavior

### Queue and uncertainty visibility

- Queue rows now show actionable classification chips for:
  - outcome (`Known|Unknown|Ambiguous|Mixed|Unsupported` where available)
  - reason code text
  - explicit unknown/mixed prompts
- Outcome coloring differentiates warning/error uncertainty from known states.

### Provenance and routing summary

- Detail panel now includes a provenance section exposing:
  - provider
  - routing reason
  - schema/taxonomy/configuration versions
  - source content version
- Missing values are shown as unavailable without fabricated fallback data.

### Source evidence modes (center panel)

- Added source-mode selection with safe fallback:
  - Original document view
  - XML evidence mode
  - Text evidence mode
- Capability-aware behavior:
  - XML mode disabled/fallback when no `xmlPath` evidence exists
  - Text mode disabled/fallback when no analysis/extracted text exists
  - unavailable capability is explicitly shown; no synthetic coordinates or XML content are invented.

### Positions and checks surfaces

- Added `Positions` tab:
  - selected field XML path
  - evidence kind
  - page region summary
  - text spans (with legacy span fallback)
- Added `Checks` tab:
  - approval-block status
  - diagnostics summary
  - existing backend-driven review hints

### Diagnostics and partial backend availability

The UI now derives diagnostics from available reason/hint signals and shows actionable entries for:
- unsupported profile
- malformed structured input
- source conflict (PDF/XML mismatch signals)

Conflict-resolution capability is currently treated as unavailable in this frontend slice and shown explicitly as unavailable, matching the partial-contract constraint.

### Acceptance semantics

- Decision bar now explicitly reinforces non-financial review semantics:
  extraction acceptance is review/release of extracted evidence, not accounting posting.
- Existing approve/reject/save/reopen/dirty-navigation protections remain unchanged.

## Deferred items

- Relocation/separation of invoice/payment/allocation maintenance controls remains tracked for UI 08/UI 10.
- Full source-conflict decision workflow depends on backend capability completion.

## Validation

- Targeted `DocumentReviewTests` suite passed after changes.
- Full solution build succeeded.
