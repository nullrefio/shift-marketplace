# AGENTS.md

## What this is

The bottom of the dependency order: every enum the platform stores, plus `PermissionConstants` and `DatabaseConstantValues`. No project or package dependencies, so any layer can reference it without pulling in EF Core.

## Conventions

- **Every enum lives here and ends in `Constants`** (standards section 3). Integer values are contractual: append, never renumber.
- `BookingStatusConstants.Confirmed/CheckedIn/Completed` are 1, 2, 3: the filtered unique index in `BookingConfiguration` is written against those integers.
- `DisciplineConstants` and `UnitTypeConstants` are enums, not lookup tables (deviation 3 in `src/AGENTS.md`).
- `WorkerTypeConstants.Contractor1099` exists for the data model only; the POC is W-2 (`docs/worker-model.md`).

## Known gaps / verification status

- Built and tested on 2026-10-25 (.NET 10 SDK, PostgreSQL 18): `dotnet build` and `dotnet test` on the whole solution pass. Counts and the open gaps are in `../AGENTS.md`.
