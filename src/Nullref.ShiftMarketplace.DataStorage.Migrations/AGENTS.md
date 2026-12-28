# AGENTS.md

## What this is

Design-time host, migration context (history table `__ef_migration`) and the runner `Program`. Local database `sm`.

## Conventions

- **`InitialCreate` does not exist yet.** Generate it: `cd src/Nullref.ShiftMarketplace.DataStorage.Migrations; dotnet ef migrations add InitialCreate -p . -s . --context DataMigrationContext`, then read the SQL (jsonb for `shift.required_certifications`, the filtered unique index, delete behaviour) and handle the `.Designer.cs` per standards section 6.
- Run the runner with `ConnectionStrings__Default` set. The API never migrates or seeds.

## Known gaps / verification status

- Built and tested on 2026-10-25 (.NET 10 SDK, PostgreSQL 18): `dotnet build` and `dotnet test` on the whole solution pass. Counts and the open gaps are in `../AGENTS.md`.
- `InitialCreate` exists and was applied to a real PostgreSQL database; `dotnet ef migrations has-pending-model-changes` reports none. The generated Designer file is deleted (standards section 6). `SCHEMA.md` was not re-diffed against the SQL line by line.
