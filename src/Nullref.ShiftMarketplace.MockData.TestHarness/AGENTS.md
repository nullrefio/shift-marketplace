# AGENTS.md

## What this is

Console that fills a migrated, empty database from MockData. `--in-memory` for a smoke run.

## Conventions

- Follow `../AGENTS.md` and `C:\code\standards.md`.
- Connection string: `--connection`, else `StandardConfig` (gitignored `appsettings.development.json`, copy from the `.example`, then `ConnectionStrings__Default`).

## Known gaps / verification status

- Built and tested on 2026-10-25 (.NET 10 SDK, PostgreSQL 18): `dotnet build` and `dotnet test` on the whole solution pass. Counts and the open gaps are in `../AGENTS.md`.
