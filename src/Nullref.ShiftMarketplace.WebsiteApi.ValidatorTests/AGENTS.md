# AGENTS.md

## What this is

Reflection convention tests (standards section 25): controllers, models, services.

## Conventions

- Ported from Timesheets with the Timesheets-specific exceptions removed.

## Known gaps / verification status

- Built and tested on 2026-10-25 (.NET 10 SDK, PostgreSQL 18): `dotnet build` and `dotnet test` on the whole solution pass. Counts and the open gaps are in `../AGENTS.md`.
- The convention tests name their exceptions (`InternalHelpers` in `ModelConventionTests`: methods that are deliberately not `[QueryMethod]`/`[CommandMethod]`).
