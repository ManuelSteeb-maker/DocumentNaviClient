---
name: validation-and-tests
description: Verify builds, xUnit tests, and regression coverage for changes in the Blazor frontend.
---

# Validation and Tests

Use this skill when finishing implementation work or checking for regressions after UI, startup, localization, or CRUD changes.

## Rules
- Verify the build after code changes.
- Run relevant tests for the impacted project(s).
- Add or update tests for behavior changes.
- Cover the branches that matter for the change.
- Keep project references and package versions coherent.
- Use the existing unit, component, and integration test projects instead of inventing new validation paths.
- If a feature cannot be tested directly, document the reason clearly.

## Example
- After changing a page or its code-behind, run the impacted component tests and any related unit tests before finishing.

## When not to use
- Pure documentation edits that do not affect code or behavior.

## See also
- `.github/skills/component-development/SKILL.md` - component-level changes.
- `.github/skills/crud-page-patterns/SKILL.md` - admin page and data-flow changes.
- `.github/skills/app-startup-and-service-registration/SKILL.md` - startup and DI changes.

## Typical checks or outputs
- Build the affected project or the whole solution if needed.
- Run `RazorApp.UnitTests`, `RazorApp.Components.Tests`, or `RazzorApp.IntegrationTests` as appropriate.
- Confirm the final result matches the repository’s existing async, localization, and UI patterns.