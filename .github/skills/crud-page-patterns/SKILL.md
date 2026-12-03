---
name: crud-page-patterns
description: Implement CRUD pages, generic grids, and admin data flows in the Blazor frontend.
---

# CRUD Page Patterns

Use this skill when working on pages that use `CrudPage`, `GenericChildCrudSection`, `InlineCollectionGrid`, or similar admin/data-management patterns.

## Rules
- Prefer composition with the existing CRUD components instead of inventing a new page framework.
- Keep endpoint names, DTOs, and filter keys aligned with the page and its models.
- If a page already inherits from a base component, avoid adding a second inheritance chain just to support CRUD behavior.
- Keep section keys, titles, and tab labels stable unless the UI contract intentionally changes.
- Update the page, models, and tests together when CRUD behavior changes.
- Preserve existing role and authorization attributes on admin pages.
- Use existing generic filters and dropdown patterns from the repo rather than custom one-off wiring.

## Example
- Update `DocumentNavi/Components/Pages/Crm/Customer.razor` together with its edit models and child address grid when changing customer management behavior.

## When not to use
- Public marketing or content pages that do not use CRUD helpers.
- Localization-only text changes.
- Startup/service-registration work.

## See also
- `.github/skills/component-development/SKILL.md` - shared Razor component behavior.
- `.github/skills/localization/SKILL.md` - titles, labels, and other user-facing text.
- `.github/skills/validation-and-tests/SKILL.md` - regression checks for CRUD changes.

## Typical checks or outputs
- Confirm create, edit, delete, filter, and detail paths still work.
- Verify child sections load and save against the intended endpoints.
- Ensure route attributes and authorization still match the page’s intent.