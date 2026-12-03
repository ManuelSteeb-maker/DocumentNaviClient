---
name: app-startup-and-service-registration
description: Configure Program.cs, dependency injection, middleware, and environment-based app settings for the Blazor apps.
---

# App Startup and Service Registration

Use this skill when changing `Program.cs`, `ServiceExtensions`, configuration loading, dependency injection, or middleware setup in `LilyMassage` or `TestUI`.

## Rules
- Keep app startup concerns in the app project, not inside components or page code.
- Preserve the existing `APP_CONFIG_ENV` configuration loading pattern when changing environment-specific settings.
- Keep `AddRazorComponents().AddInteractiveServerComponents()` and `AddRazorComponentClientServices(builder.Configuration)` wiring aligned with the app’s existing setup.
- Keep HTTP client registration and base-address handling correct for the app being changed.
- Avoid moving feature logic into startup; register services only.
- Keep MudBlazor and other shared service registrations consistent with the repo’s current setup.

## Example
- Add a new scoped service in `ServiceRegistration.cs` and verify it is available from the affected pages.

## When not to use
- Component markup, page logic, or translation-key work.
- CRUD composition changes that do not affect service wiring.

## See also
- `.github/skills/component-development/SKILL.md` - page and layout code that consumes the registered services.
- `.github/skills/validation-and-tests/SKILL.md` - build and test checks after startup changes.
- `README.md` - app roles and integration context.

## Typical checks or outputs
- Confirm the app builds and starts with the updated registration.
- Verify services resolve from the affected component or page.
- Validate environment-specific settings still load in local and Docker scenarios.