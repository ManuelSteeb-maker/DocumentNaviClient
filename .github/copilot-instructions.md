# Copilot Instructions

## Purpose

This repository contains two Blazor Server applications, `LilyMassage` and `TestUI`, plus supporting xUnit test projects. Treat this file as the leading repository guidance.

If repository-specific README or local docs define stricter rules, follow those first.

## Repository Context

- `LilyMassage` is the customer-facing site for the massage business.
- `TestUI` is the admin and test application for CRM-style and component-showcase workflows.
- Shared frontend behavior relies on `Razor.Components`, `MudBlazor`, `LanguageService`, and the existing code-behind patterns already used in the repo.
- Environment-specific app configuration uses the `APP_CONFIG_ENV` startup pattern.
- Tests live under `Tests/RazorApp.UnitTests`, `Tests/RazorApp.Components.Tests`, and `Tests/RazzorApp.IntegrationTests`.

## Skill Structure

- Treat this `copilot-instructions.md` file as the leading repository guidance.
- Keep reusable task guidance in `.github/skills/<skill-name>/SKILL.md`.
- Use one folder per skill and one `SKILL.md` entry point per folder.
- Reuse an existing skill before introducing a new one.
- When multiple skills apply, start with the narrowest matching implementation skill, add supporting skills only when needed, and finish with `validation-and-tests` when behavior changes.

## Skills

Use the matching skill when the task fits its scope. If a task crosses multiple areas, start with the most specific implementation skill and keep these baseline instructions as the source of truth.

- `component-development` — Razor components, layouts, code-behind, and shared UI behavior.
- `crud-page-patterns` — CRUD pages, generic grids, child sections, and admin data flows.
- `localization` — translation keys, locale JSON, and `LanguageService` usage.
- `app-startup-and-service-registration` — `Program.cs`, DI, middleware, and app settings.
- `documentation-and-guidance-workflow` — README and Copilot guidance updates.
- `validation-and-tests` — builds, xUnit tests, and regression checks.

## Repo Conventions

- Write Markdown documentation in English.
- Always use `LanguageService` for user-visible text in the Blazor apps; do not add keys to JSON locale files as they are no longer used.
- Use context-specific localization keys instead of broad shared keys like `Document.Common.Refresh` when wording should differ by feature scope.
- Keep UI concerns.
- Prefer the existing `Razor.Components` and `MudBlazor` patterns already used in the repo.
- For TestUI admin UIs, prefer framework controls (CrudPage, GenericGrid, existing CRUD patterns) over custom-built table/form controls; use custom controls only when necessary, with likely exception for user assignment flows.
- Add or update tests when behavior changes.
- Add XML docs to new public, protected, and internal members, including test helpers when useful.
- Keep async flows async and dispose event handlers or subscriptions.
- Preserve the existing `APP_CONFIG_ENV` loading pattern in app startup code.
- Keep README and `.github` guidance aligned when repository workflows or conventions change.
- Page components should inherit from framework Base rather than ComponentBase unless explicitly required and agreed.
- When implementing requested frontend changes, limit edits to the explicitly specified files and avoid introducing new components unless explicitly requested.

## Role Assignment Flow

- When discussing role assignment flow in this repository, assume the expected pattern is that UI calls backend API endpoints rather than calling Keycloak directly from the UI.

## Common Mistakes

- Editing a page without updating its matching code-behind or tests.
- Adding CRUD behavior without keeping DTOs, endpoints, and filters aligned.
- Putting startup or service wiring into component code or page logic.
- Updating README or guidance files without checking that the linked skill files still match.
- Skipping build or targeted tests after behavior changes.

## Validation Expectations

- Build the affected app or solution.
- Run the relevant unit, component, and integration tests for the touched area.
- Sanity-check both `LilyMassage` and `TestUI` when shared behavior changes.
- Follow the repository’s existing async, localization, and UI patterns.
- Verify updated documentation links and skill names resolve to real files.

## User Preferences

- Prefer simple, direct fixes; avoid creating temporary files in the workspace.
- Clearly indicate when changing shared/base components is required or if a fix can be solved locally in feature/page code.
- Continue implementation flow without asking for confirmation at each step.

## Component Injection Guidelines

- Inject `CurrentUserService` in the `Base` component for all inheriting components.
- Only inject `CurrentUserService` explicitly in components that do not inherit from `Base`.
