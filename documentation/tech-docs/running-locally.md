# Running locally

Prerequisites: .NET 10 SDK (pinned in `global.json`), internet access for NuGet (`nuget.config`; `Nullref.*` comes from nuget.nullref.io), PostgreSQL, Node 22.

```
cd src
dotnet build ShiftMarketplace.slnx
dotnet test  ShiftMarketplace.slnx
```

Configuration comes from environment variables or an `appsettings.development.json` (git-ignored) next to the project; copy
`appsettings.development.example.json` in `Nullref.ShiftMarketplace.WebsiteApi` and `Nullref.ShiftMarketplace.DataStorage.Migrations` and fill in
the connection string and a JWT signing key of at least 32 characters. The host refuses to start without them.

```
# create / update the schema
dotnet run --project Nullref.ShiftMarketplace.DataStorage.Migrations

# demo data (empty, migrated database only; about 1.5 minutes)
dotnet run --project Nullref.ShiftMarketplace.MockData.TestHarness -- --connection "<connection string>"

# the API on http://localhost:6290 (swagger at /api/swagger in Development)
dotnet run --project Nullref.ShiftMarketplace.WebsiteApi

# the website on http://localhost:5734
cd Nullref.ShiftMarketplace.Website
npm ci
npm run dev
```

Demo accounts: `admin@example.com`, `manager1@example.com` ... `manager8@example.com` and the seeded clinician accounts (see the seed output); the password for all of them is `Demo-pass-2026`.

Tests: `npm run verify` for the website. The PostgreSQL concurrency test needs `SM_TEST_POSTGRES` set to a connection string for a scratch
database (it is dropped and recreated, so use a name other than the one you are connected to). `npm run test:e2e` needs the API seeded and running.
