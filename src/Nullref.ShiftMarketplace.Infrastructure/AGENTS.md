# AGENTS.md

## What this is

Cross-cutting code with no EF dependency: settings POCOs (`JwtSettings`, `NotificationSettings`), `PasswordHasher`/`PasswordPolicy`, `SecureToken`, `RolePermissions`, `StandardConfig`, `AutoTrim`, `ValidatableObjectExtensions`, `GeoDistance`, `FacilityCalendar` (NodaTime shift arithmetic), `UnitCertificationDefaults`.

## Conventions

- Most files are ported from `C:\code\timesheets\src\Nullref.Timesheets.Infrastructure` with the namespace renamed.
- `RolePermissions` is where roles map to permissions. A clinician never holds `BillRateView`; a facility user never holds `PayRateView`. `RolePermissionsTests` guards both.
- `FacilityCalendar.PaidMinutes` counts elapsed instants, so a daylight-saving night is 11 or 13 hours (decision D7).
- `UnitCertificationDefaults` is common practice, not a regulatory list (`docs/step-1-decisions.md`).

## Known gaps / verification status

- Built and tested on 2026-10-25 (.NET 10 SDK, PostgreSQL 18): `dotnet build` and `dotnet test` on the whole solution pass. Counts and the open gaps are in `../AGENTS.md`.
