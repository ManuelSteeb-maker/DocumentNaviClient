---
name: component-development
description: Implement Razor components, layouts, and shared UI behavior for the Blazor apps in this repository.
---

# Blazor Component Development

Use this skill when creating or changing Razor components, code-behind files, layouts, or shared UI behavior in `LilyMassage` or `TestUI`.

## Rules
- Keep business and domain logic out of UI-only components.
- Keep `.razor` markup and `.razor.cs` code-behind aligned.
- Prefer the existing `Razor.Components`, `MudBlazor`, and base-component patterns already used in the repo.
- Dispose event handlers and subscriptions when components subscribe to `LanguageService.OnChange` or similar events.
- Use XML documentation for new public, protected, and internal members, including test helpers when relevant.
- Avoid hard-coded user-visible text; use the localization skill when text changes.
- Keep async flows async and avoid blocking calls in component lifecycle methods.
- Avoid commented-out code and unnecessary duplicate component variants.

## Example
- Add a new page section in `Home.razor` and keep its lifecycle logic in the matching `.razor.cs` file.

## When not to use
- CRUD page composition, admin grid flows, or child edit sections.
- Translation-key or locale-file updates only.
- Program/startup or service-registration changes.

## See also
- `README.md` - repository overview and app roles.
- `.github/skills/crud-page-patterns/SKILL.md` - page composition for admin CRUD flows.
- `.github/skills/localization/SKILL.md` - user-visible text and translation keys.
- `.github/skills/validation-and-tests/SKILL.md` - build and test validation after UI changes.

## Typical checks or outputs
- Confirm the component renders in the correct app and route.
- Verify lifecycle changes do not break disposal or event handling.
- Keep component-specific styling scoped and consistent with existing patterns.