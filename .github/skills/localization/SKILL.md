---
name: localization
description: Use LanguageService for all user-visible text in the Blazor apps, and handle missing keys through the existing missing-localization flow.
---

# Localization

Use this skill when changing user-visible text, translation keys, or `LanguageService` usage.

## Rules
- Use `LanguageService.T(...)` for all user-visible text; never use hard-coded UI literals.
- Keep key names consistent with the repository’s existing namespaces and naming style.
- If no key is found, the existing missing-localization mechanism records an entry; do not add keys to JSON files, as they are no longer used.
- Keep language-change event subscriptions paired with clean disposal.
- Prefer reusable keys and shared wording when the same concept appears in multiple places.
- Do not use localization work to rename non-user-facing identifiers or technical constants.

## Example
- Use a new `Home.*` key via `LanguageService.T(...)` in `DocumentNavi/Components/Pages/Home.razor`; the missing-localization flow covers keys that do not resolve yet.

## When not to use
- Internal constants, endpoint names, or model property names that are not shown to users.
- Startup wiring or component structure changes that do not affect text.

## See also
- `.github/skills/component-development/SKILL.md` - component lifecycle and UI behavior.
- `.github/skills/crud-page-patterns/SKILL.md` - localized labels in CRUD pages.
- `.github/skills/validation-and-tests/SKILL.md` - checks after text or key changes.

## Typical checks or outputs
- Verify every new key is resolved by `LanguageService` (no missing-key entry is logged).
- Confirm the page still updates when the language changes.
- Check for missing-key fallbacks or untranslated strings in the UI.