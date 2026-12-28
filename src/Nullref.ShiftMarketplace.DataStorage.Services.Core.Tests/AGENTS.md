# AGENTS.md

## What this is

Service tests over the real service graph on an in-memory database (`ServiceHarness`).

## Conventions

- `FoundationTests` covers step 4: sign-in, permissions, facility scope, user administration. `CronScheduleTests` covers the job scheduler.
- **The concurrent-claim test (decision D6) must run on PostgreSQL, not InMemory**, because the filtered unique index and the transaction are what it proves. Not written yet.

## Known gaps / verification status

- Built and tested on 2026-10-25 (.NET 10 SDK, PostgreSQL 18): `dotnet build` and `dotnet test` on the whole solution pass. Counts and the open gaps are in `../AGENTS.md`.
