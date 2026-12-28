# AGENTS.md

## What this is

`ICredentialStatusProvider` (never throws): the Credential Vault client plus a local stand-in over `clinician_credential_snapshot`.

## Conventions

- **Empty.** Written in step 7.

## Known gaps / verification status

- Built and tested on 2026-10-25 (.NET 10 SDK, PostgreSQL 18): `dotnet build` and `dotnet test` on the whole solution pass. Counts and the open gaps are in `../AGENTS.md`.
- Still the local stand-in (`LocalCredentialStatusProvider`); the live integration is open because no Credential Vault API exists.
