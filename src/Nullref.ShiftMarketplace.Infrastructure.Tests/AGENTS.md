# AGENTS.md

## What this is

Unit tests for Infrastructure: `GeoDistance`, `RolePermissions`, `FacilityCalendar` (spring-forward and fall-back overnight shifts), `UnitCertificationDefaults`.

## Conventions

- Follow `../AGENTS.md` and `C:\code\standards.md`.

## Known gaps / verification status

- Built and tested on 2026-10-25 (.NET 10 SDK, PostgreSQL 18): `dotnet build` and `dotnet test` on the whole solution pass. Counts and the open gaps are in `../AGENTS.md`.
