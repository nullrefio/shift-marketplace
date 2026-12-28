# AGENTS.md

## What this is

Pushes a completed booking to Timesheets as a one-shift assignment; queued, never throws.

## Conventions

- **Empty.** Written in step 12. Timesheets has no endpoint made for marketplace bookings (`docs/step-1-decisions.md`).

## Known gaps / verification status

- Built and tested on 2026-10-25 (.NET 10 SDK, PostgreSQL 18): `dotnet build` and `dotnet test` on the whole solution pass. Counts and the open gaps are in `../AGENTS.md`.
- Still the log-only gateway; Confirming that a booking arrives in Timesheets is still open.
