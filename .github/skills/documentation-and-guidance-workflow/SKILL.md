---
name: documentation-and-guidance-workflow
description: Update README and Copilot guidance files while keeping repository guidance coherent and accurate.
---

# Documentation and Guidance Workflow

## When to use
- Editing `README.md` or `.github/*.md` guidance files.
- Adding or reorganizing Copilot skill documentation.
- Fixing terminology, navigation, or cross-reference drift across repository docs.
- Documenting a workflow or architecture change after code updates.

## Rules
- Keep documentation in English.
- Treat `.github/copilot-instructions.md` as the leading repository guidance.
- Use relative links and keep referenced file names accurate.
- Prefer refining existing docs over creating overlapping guides.
- Keep documentation aligned with the actual solution structure and project names.
- Update the main instructions and any related skill files together when repository guidance changes.
- Do not copy framework or other-repo guidance verbatim when it is not true for this repo.

## Examples
- Update `.github/copilot-instructions.md` and add matching `.github/skills/<skill-name>/SKILL.md` files.
- Revise `README.md` when a project role, setup step, or repo convention changes.
- Adjust guidance wording after renaming or adding a skill folder.

## When not to use
- Code-only changes with no documentation or guidance impact.
- One-off inline XML doc edits that do not change repository guidance.
- Feature work where the primary problem is persistence, CRUD behavior, or testing behavior.

## See also
- `../../copilot-instructions.md`
- `../../README.md`

## Typical checks or outputs
- Updated links that resolve to real files.
- Consistent terminology across README and `.github` guidance.
- A concise note of which guidance files were added or aligned.
