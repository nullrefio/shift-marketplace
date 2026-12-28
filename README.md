<p align="center">
  <a href="https://shiftmarketplace.cc/video"><img src="docs/images/hero.png" alt="Shift Marketplace: fill every shift, see every dollar. Watch the walkthrough." width="100%"></a>
</p>

<h3 align="center">A full-stack staffing marketplace that fills open nursing and therapy shifts</h3>

<p align="center">
  <a href="https://shiftmarketplace.cc/video"><b>▶ Watch the 3-minute narrated walkthrough</b></a> ·
  <a href="https://shiftmarketplace.cc/demo"><b>Try the live demo (one-click sign-in)</b></a>
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10">
  <img src="https://img.shields.io/badge/PostgreSQL-EF%20Core-4169E1" alt="PostgreSQL">
  <img src="https://img.shields.io/badge/React-18-61DAFB" alt="React 18">
  <img src="https://img.shields.io/badge/TypeScript-5-3178C6" alt="TypeScript">
  <img src="https://img.shields.io/badge/status-proof%20of%20concept-orange" alt="Proof of concept">
</p>

## Overview

Hospitals and care facilities often need one nurse or therapist for one shift, at short notice. Filling it by phone is slow, and every unfilled shift is lost revenue for the staffing agency and a gap on the unit.

Shift Marketplace runs that process end to end. A facility posts a shift. The system works out who is qualified to work it on that date, offers it to them in order of preference, and books the first acceptance without double-booking. It then follows the shift through check-in, sign-off and pay, and shows the agency what it earned and what it missed.

It serves three groups from one application:

| Who | What they get |
|---|---|
| **Staffing agency** | Revenue, margin, fill rate and time to fill; forecast of shortfalls; compliance and audit tools |
| **Facilities** | Posting, a live fill board, their own float pool, savings and budget tracking |
| **Clinicians** | A phone-friendly list and map of shifts, offers by text, check-in, earnings and instant pay |

> This is a proof of concept running on demonstration data. It is not a commercial service.

**By the numbers:** 142 API endpoints · 39 database tables · 30+ screens · 5 user roles in the demo · over 500 automated test cases

## How a shift gets filled

```mermaid
flowchart LR
  A[Facility posts a shift] --> B[Eligibility check]
  B --> C[Offers: favourites, float pool, network]
  C --> D[Clinician claims in app or replies YES]
  D --> E[Check in, work, sign off]
  E --> F[Hand-off to timesheets and pay]
```

## What it does

### See the business at a glance
Revenue, gross margin, fill rate and time to fill, broken down by facility and month. Missed revenue shows what unfilled shifts cost, a heatmap shows where demand goes unmet, and a forecast flags shortfalls while there is still time to recruit.

![Executive overview](docs/images/overview.png)

### Post a week of shifts in a minute
Facilities post a single shift or a weekly grid. Rates come from the rate card, and a recommended incentive is based on what similar shifts took to fill.

![Post shifts](docs/images/post-shifts.png)

### Track every open shift
The fill board shows open, requested, filled and unfilled shifts. Each facility chooses instant booking or reviews requests first.

![Fill board](docs/images/fill-board.png)

### Escalate automatically
An unfilled shift moves through the facility's own plan: favourites, float pool, all eligible clinicians, a wider radius, an added incentive, then an alert to the agency. Each step is recorded on the shift.

![Shift detail](docs/images/shift-detail.png)

### Offer shifts by text
Clinicians get offers by text, email or push, and can book by replying `YES`. Consent, quiet hours, daily limits and `STOP` are honoured. *(Message delivery is simulated.)*

![Clinician's phone](docs/images/phone-texts.png)

### Built for a clinician's phone

| Shifts for me | Map | Earnings |
|:---:|:---:|:---:|
| <img src="docs/images/clinician-shifts.png" alt="Shifts for me" width="260"> | <img src="docs/images/clinician-map.png" alt="Shifts on a map" width="260"> | <img src="docs/images/clinician-earnings.png" alt="Earnings" width="260"> |

Clinicians see only shifts they qualify for, with pay and distance. They can message the unit, check in on arrival, swap a shift with a qualified colleague and request early pay.

<sub>Map data © OpenStreetMap contributors.</sub>

### Explain every eligibility decision
Discipline, certifications, unit experience, availability, overlapping bookings, travel radius and facility blocks are all checked against the shift's date. Staff can see, in plain words, why someone was not offered a shift.

![Eligibility explanation](docs/images/eligibility.png)

### Stay ahead of compliance
Clinicians upload credentials for review. Expiring ones are listed 30, 60 and 90 days out along with the booked shifts at risk. An audit log and a compliance export cover every worked shift.

![Expiring credentials](docs/images/expiring-credentials.png)

### Show facilities what they save
Savings against agency and overtime rates, spend against monthly budget, and a monthly business review.

![Value and budget](docs/images/value.png)

## Engineering highlights

| Problem | How it is handled |
|---|---|
| **Two people claim the same shift at once** | A filtered unique index plus an overlap check in the same transaction, under a database advisory lock. A concurrency test fires simultaneous claims and expects one booking. |
| **One set of rules, several uses** | A single eligibility engine decides who is offered a shift, re-checks at claim time and 24 hours before, and writes the plain-words explanation. |
| **Front end drifting from the API** | TypeScript types are generated from the API's OpenAPI document, with a check that fails when they are stale. |
| **Shifts across time zones and clock changes** | Times are stored in UTC with the facility's time zone; overnight and daylight-saving shifts are tested. |
| **Who may see what** | Role-based permissions read on every request, plus data scoping in the service layer. Facilities see only their own data. |
| **Proving what happened** | Every command writes an audit event to a table that a database trigger keeps append-only. Bookings store the credentials valid on the shift date. |
| **Sign-in safety** | Signed tokens, PBKDF2 password hashing and rate limiting. |
| **Services that do not exist yet** | Email, SMS, payouts and others sit behind interfaces with simulations, each [documented](docs/stubs.md) with what would replace it. |

### Architecture

```mermaid
flowchart LR
  W[React + TypeScript website] -->|REST| A[.NET 10 API]
  A --> S[Feature services<br>CQRS with MediatR]
  S --> D[(PostgreSQL<br>EF Core)]
  S --> I[Integration interfaces<br>email, SMS, push, payouts]
  J[Scheduled jobs<br>escalation, reminders, reviews] --> S
```

**Stack:** C# / .NET 10, ASP.NET Core, EF Core, PostgreSQL, React 18, TypeScript, Vite, TanStack Query, Leaflet, Vitest, Playwright, Docker.

Read more: [architecture](documentation/tech-docs/architecture.md) · [eligibility and booking](documentation/tech-docs/eligibility-and-booking.md) · [API contract](documentation/tech-docs/api-contract.md)

## Try it yourself

Open the [live demo](https://shiftmarketplace.cc/demo) and pick a role.

| Role | Try this |
|---|---|
| **Facility manager** | **Post shifts**, then watch them on the **Fill board**. Open a shift to see who could work it. |
| **ICU nurse** | Narrow the window to phone width. Browse **Shifts for me** as a list or map, take one, then check **My schedule** and **Earnings**. |
| **Scheduler** | Work the fill board, and use **Why not offered?** to see each requirement for a clinician. |
| **Agency admin** | Start at **Overview** for revenue, margin and missed revenue. Review credentials and escalation settings. |
| **Account manager** | Look over facility relationships, rates and reports. |

## Scope and limits

Email, SMS, push, PDF rendering and payouts are simulated. Credential and timesheet systems are not connected. The model assumes W-2 per diem staff, and worker classification needs legal review before any real launch ([details](docs/worker-model.md)).

<details>
<summary><b>For developers: run it locally</b></summary>

<br>

**You need:** .NET 10 SDK, PostgreSQL, Node 22, and internet access for NuGet (the `Nullref` libraries come from the public feed at nuget.nullref.io; see `src/nuget.config`).

First copy `appsettings.development.example.json` to `appsettings.development.json` in both `Nullref.ShiftMarketplace.WebsiteApi` and `Nullref.ShiftMarketplace.DataStorage.Migrations`. Fill in the connection string and a JWT signing key of at least 32 characters.

```bash
cd src
dotnet build ShiftMarketplace.slnx

# create the schema, then load demo data into the empty database
dotnet run --project Nullref.ShiftMarketplace.DataStorage.Migrations
dotnet run --project Nullref.ShiftMarketplace.MockData.TestHarness -- --connection "<connection string>"

# API: http://localhost:6290  (Swagger at /api/swagger)
dotnet run --project Nullref.ShiftMarketplace.WebsiteApi

# website: http://localhost:5734 (second terminal, from the repository root)
cd src/Nullref.ShiftMarketplace.Website
npm ci
npm run dev
```

Then open <http://localhost:5734/demo>. Full details: [running locally](documentation/tech-docs/running-locally.md).

Tests:

```bash
(cd src && dotnet test ShiftMarketplace.slnx)
(cd src/Nullref.ShiftMarketplace.Website && npm run verify)
```

| Path | What is there |
|---|---|
| `src/` | .NET solution and the React website |
| `documentation/` | Feature tour and technical docs |
| `docs/` | Design decisions, worker model, stubs |
| `deploy/` | [Deploy to your own server](deploy/README.md) with one script |
| `demo/` | Scripted screen capture and narrated video pipeline |

</details>

## License

Copyright (c) 2026 Chris Davis. Free for noncommercial use under the [PolyForm Noncommercial License 1.0.0](LICENSE).
All other rights are reserved. **For commercial use, contact Chris Davis at [cdavis@nullref.io](mailto:cdavis@nullref.io).**
