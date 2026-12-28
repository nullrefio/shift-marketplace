# AGENTS.md

## What this is

`*ControllerIT` (a 401 test per controller via reflection), `AuthControllerIT`, `ApiSpecTest`, host tests.

## Conventions

- Only `AuthController` and `UserController` exist, so only those are covered.

## Known gaps / verification status

- Built and tested on 2026-10-25 (.NET 10 SDK, PostgreSQL 18): `dotnet build` and `dotnet test` on the whole solution pass. Counts and the open gaps are in `../AGENTS.md`.
- `ApiSpecTest` regenerates `Nullref.ShiftMarketplace.Website/openapi.json`; commit the result and run `npm run api:types`.
