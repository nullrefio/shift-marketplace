# AGENTS.md

## What this is

`src/` holds **Nullref.ShiftMarketplace**: a .NET 10 backend (EF Core / PostgreSQL, feature-sliced services, a REST API) and a React website. A facility posts a single open shift; nearby clinicians who are already credentialed for it are notified
and claim it; the worked shift is handed to Timesheets. It is a proof of concept, not a live service.

**The coding standard is `C:\code\standards.md`.** The reference layouts are `C:\code\locumtenens\src` and, the closest match
(single tenant, JWT, same layers), `C:\code\timesheets\src`. Do not invent new structure; follow the standard and record
deviations here. If a decision and the standard disagree, **stop and ask**.

> **Use only `Nullref.*` shared packages.**

## Projects

| Project | Role |
|---|---|
| `Nullref.ShiftMarketplace.Domain.Types` | Every `...Constants` enum, `PermissionConstants`, `DatabaseConstantValues`. No dependencies. |
| `Nullref.ShiftMarketplace.Infrastructure` | Cross-cutting code with no EF dependency (settings, auth helpers, `GeoDistance`, `FacilityCalendar`). |
| `Nullref.ShiftMarketplace.Infrastructure.Tests` | Unit tests for Infrastructure. |
| `Nullref.ShiftMarketplace.DataStorage` | Entities, configurations, `DataContext`, `SCHEMA.md`. |
| `Nullref.ShiftMarketplace.DataStorage.Migrations` | Design-time host, migrations, runner. |
| `Nullref.ShiftMarketplace.Integrations.CredentialVault` | `ICredentialStatusProvider`: Credential Vault client + local stand-in.  |
| `Nullref.ShiftMarketplace.Integrations.Notifications` | `INotificationService`: log-only, email, push (no transport wired). |
| `Nullref.ShiftMarketplace.Integrations.Timesheets` | Booking to Timesheets hand-off (log-only gateway). |
| `Nullref.ShiftMarketplace.DataStorage.Services.Core` | Feature slices, `ServiceBase`, `RecurringJobs/`. |
| `Nullref.ShiftMarketplace.DataStorage.Services.Core.Tests` | Service tests over an in-memory `DataContext`. |
| `Nullref.ShiftMarketplace.MockData` / `.TestHarness` | Seeded demo data and the console that loads it. |
| `Nullref.ShiftMarketplace.WebsiteApi` | REST API on port 6290. |
| `Nullref.ShiftMarketplace.WebsiteApi.Tests` / `.ValidatorTests` | Controller integration tests; reflection convention tests. |
| `Nullref.ShiftMarketplace.Website` | React 18 + Vite + TanStack Query, dev server on port 5734. Not in the `.slnx`; built with npm (`npm run verify`). |

Dependency order: **Domain.Types <- Infrastructure <- DataStorage <- Integrations.{CredentialVault,Notifications,Timesheets} <-
Services.Core <- WebsiteApi.** Migrations <- DataStorage. MockData <- Services.Core. Each `*.Tests` project references what it covers.

## Commands

`global.json` pins the .NET 10 SDK (`10.0.100`, `rollForward: latestFeature`). `Nullref.*` packages come from the public feed `https://nuget.nullref.io/index.json` (see `nuget.config`).

```
dotnet build ShiftMarketplace.slnx
dotnet test  ShiftMarketplace.slnx

# migrations (a local PostgreSQL database named sm)
cd Nullref.ShiftMarketplace.DataStorage.Migrations
dotnet ef migrations add <PascalName> -p . -s . --context DataMigrationContext
$env:ConnectionStrings__Default = "Host=localhost;Database=shifts;Username=postgres;Password=<local password>"
dotnet run                                    # applies migrations

# seed, then run the API
dotnet run --project Nullref.ShiftMarketplace.MockData.TestHarness -- --connection "Host=localhost;Database=shifts;Username=postgres;Password=<local password>"
$env:Jwt__SigningKey = "<at least 32 characters>"
dotnet run --project Nullref.ShiftMarketplace.WebsiteApi         # http://localhost:6290
```

## Decisions

decision D1-D12 are adopted as recommended (`../docs/step-1-decisions.md`). D1: **W-2 per diem only**; worker classification is a
legal question to put to counsel before any real launch (`../docs/worker-model.md`).

## Database

Single-tenant `ContextBase`; snake_case; one ICU case-insensitive collation; `SCHEMA.md` lists every table. Entities follow the
"New entity" checklist (standards section 28). Seeding is a service (MockData), never a migration or API startup.

- **Double-booking (D6):** a filtered unique index on `booking.shift_id` where `status IN (1, 2, 3)`, plus a clinician-overlap check in
  one transaction in the claim service. The concurrency test must run on PostgreSQL.
- **Time (D7):** `shift.start_timestamp`/`end_timestamp` are UTC; `shift.time_zone_id` is the facility's zone when the shift was posted.

## Service layer and API

Feature slices under `Features/<Noun>/{Models,Services,Utilities}`; services inherit `ServiceBase`, are `[ScopedLifetime]`, use classic
constructors, and take the caller from `_userContextService`, never from a parameter. Controllers call `_mediator.Send`; the
`CommandQueryGenerator` turns `[QueryMethod]`/`[CommandMethod]` interface methods into MediatR requests. Scope (facility users see only
their facility, clinicians only shifts they are eligible for and their own bookings) is enforced in the service on top of the
controller's `[HasPermission]`.

## Deviations from `C:\code\standards.md`

1. **Unique indexes are fluent as well as `[Indexed]`.** `IndexedAttribute(isUnique: true)` builds a non-unique index in
   `Nullref.EFCore.Extensions` 2026.922.700 (same finding as Timesheets and locumtenens). Revisit when the package is fixed.
2. **Money columns re-apply `[Column(TypeName = ...)]` after the base `OnModelCreating`** in `DataContext` (the Timesheets precedent).
3. **`DisciplineConstants` and `UnitTypeConstants` are enums, not lookup tables.** The eligibility engine and the default
   certifications switch on them; if an agency needs to add a discipline without a deploy, move them to tables.
4. **Two tables beyond the first data model:** `facility_user` and `device_token` (`../docs/step-1-decisions.md`).
5. **Nullable enums have no `[EnumConstraint]`.** The attribute rejects null (same finding as Timesheets `InvoiceLine.RateType`). Services only assign a real value or null.
6. **Small lists are unpaged `List<T>`** (requests per shift, eligible clinicians, facilities, units); the big ones page (see the audit items below).
7. **MockData seeds through the real services** rather than DataStorage only, so the data obeys every rule; it is slower (about 3 minutes with six months of history: the recent weeks go through the services, older history is written directly).
8. **Recurring jobs.** No scheduler package exists for this solution, so `RecurringJobBase` derives from `ServiceBase` and takes `IServiceConfiguration`
   (the standard says `IRecurringJobConfiguration`), and `ShiftLifecycleJob` has no lifetime attribute (it is built through `ActivatorUtilities`).
9. **The lifecycle job does its per-record work itself** instead of queueing tasks (no task package, single tenant).
10. **`NotificationService` de-duplicates senders by channel** because the DI scan registers each sender twice.
11. **`PostgresConcurrencyTests` creates its database with raw SQL** because `EnsureCreated` passes `ci_collation` as `LC_COLLATE`.
12. **`IDateService` and `AddMediatR` are registered by hand** in `ApiServiceExtensions` (framework glue).

## Known gaps / verification status

**Verified on 2026-10-25** (.NET 10 SDK, PostgreSQL 18, Node 22; run from a scratch copy and synced back):

- `dotnet build ShiftMarketplace.slnx` succeeds; `dotnet test` passes: Infrastructure.Tests 14, Services.Core.Tests 82 (including
  `PostgresConcurrencyTests.TwoSimultaneousClaims_ProduceExactlyOneBooking` on PostgreSQL, run with `SM_TEST_POSTGRES` set), WebsiteApi.Tests 93
  (including `ApiSpecTest`), WebsiteApi.ValidatorTests 25.
- `InitialCreate` was generated, reviewed and applied to PostgreSQL; the model has no pending changes. The seed ran against it (about 1.5 minutes;
  all 7 shift and 6 booking statuses appear). The API ran against the seeded database: login, 401 without a token, scoped shift lists, the fill-rate
  report, pay rate hidden from facility managers, swagger. Demo password for every seeded account: `Demo-pass-2026`.
- Website: `npm run verify` passes (32 Vitest tests), `api:types:check` passes, and `openapi.json` is committed.
- Env vars: `SM_TEST_POSTGRES` (scratch database for the concurrency test), `SM_SEED_VERBOSE=1` (seed prints suppressed rule exceptions).

**Open:**

- **Step 18 (integrations live)** cannot be done here: no Credential Vault API exists and Timesheets has no endpoint for marketplace bookings, so
  `LocalCredentialStatusProvider` and the log-only Timesheets gateway remain stand-ins; `clinician_credential_snapshot` stays. No licensure-compact
  data exists anywhere in the portfolio. Email and push have no transport wired (kill switches default off; with one on, attempts log as failed).
- **Not run:** the Playwright flow (no browser or live stack in the verification environment), an upload of `deploy/` to a real server, and anything on a real device.
  The Definition of Done item "Playwright flow passes against the live API" is therefore **not met**.
- Worker model is W-2 only; SMS and location check-in are out of scope; the map view for "shifts for me" is not built.
- **Standards audit (2026-10-25) items not fixed**, none affecting data integrity or security:
  - Mapping (section 10), services layer standardized 2026-10-28 (not compiled): the self-contained entity-to-model mappers of Availability, Booking, Consent, Credential,
    CredentialDocument, CredentialExpiry, Earnings, Escalation, FloatPool, Outbox, Phone, Rating, RateCard, Report, ShiftMessage, SignOff, Swap, TimesheetPush,
    UnitExperience, User and Value are extension methods in `Features/<Noun>/Utilities/Extensions.cs`. Audit and Shift enrich a page after `ToPagedModel` (actor names in one batch).
    Left as they are: mappers that need composed data (Eligibility private `ToModel`, `ToLine` in Earnings, Booking `ShiftRequestModel`) and the `new XModel { }` projections
    in `Apply` methods. Moving a projection out of a `Mapper(...)` lambda makes EF materialise the entity, so each needs its `Include` chain checked and a test run on PostgreSQL.
    Features without `Utilities/`: Auth, FacilityPreference, FavoriteFacility, Message, Paging, Reliability, ShortLink, SmsInbound; without `Models/`: Reliability, ShiftOffer (section 8).
    Not yet aligned with `IServiceConfiguration`: ConsentRecorder (re-injects `IDateService`, takes `DataContext`), TokenService, PayoutProvider, AuditBehavior.
  - Paging (2026-10-27): `GET /shift`, `/booking/mine`, `/eligibility/shifts-for-me`, `/report/notification` and
    `/report/timesheet-push` and `/credential-expiry` (rows paged, counts from `/credential-expiry/summary`) return `PaginatedResponseModel<T, TFilter>` through `Mapper(...).ApplySort().ToPagedModel(...)`; default page 25, maximum
    500 (`ListFilterModel`), `[Sortable]` on the model, newest first. The silent caps (500/200/200/500) are gone. `ShiftService.List` cuts From/To per
    time zone on the facility's local date. `ListShiftsForMe` (step 21) filters in SQL first (discipline, open, future, active facility, not blocked, no overlapping booking, facility inside a
    bounding box of the travel radius; `GeoDistance.BoundingBox`), then runs the eligibility engine on that set, then pages. Still open: `ListEligibleClinicians`, `ListRequests` and the other small lists still return `List<T>`.
  - Business review, compliance export, audit log (2026-10-27): every MediatR command now writes one `audit_event` after it succeeds
    (`AuditBehavior`, registered in `ApiServiceExtensions`; ids and a sentence only, never the request body; sign-in is excluded; a failed command writes nothing).
    The table is append-only in `DataContext` and by a Postgres trigger. `booking.eligibility_snapshot_json` stores the credentials valid on the shift date when the booking is made;
    `Features/Compliance` exports worked shifts from that snapshot (never today's credentials) and names the approver from the audit event. `Features/BusinessReview` builds the
    monthly review from the analytics, value and budget numbers (facility-safe: no pay cost or margin), a PDF through `IPdfRenderer` (stub `PDF-RENDER`, `docs/stubs.md`, new project
    `Integrations.Documents`) and an email to the facility's managers; `BusinessReviewJob` sends last month's review once, on the first at 07:00 facility time. New permissions `AuditView`
    (Admin, AccountManager), `ComplianceExport` (those two and FacilityManager), `BusinessReviewView` (Admin, AccountManager, Viewer, FacilityManager, FacilityScheduler).
    Email goes through `INotificationService` (it uses the outbox since step 28). Seed: `MockDataCompliance.cs`.
  - Transports, outbox and templates (2026-10-27): `notification_outbox` keeps every rendered email, text and push in full with
    `Queued -> Sent -> Delivered`; `OutboxDeliveryJob` (every minute) moves the simulated ones along and updates the matching `notification_log` row. New channels `Sms` and
    `InApp`, new statuses `Queued` and `Delivered`. Senders render a template (built in, or an admin's `message_template` row edited at `/settings/messages`) and call
    `IEmailTransport` / `ISmsTransport` / `IPushTransport` (simulated; stubs `EMAIL-TRANSPORT`, `SMS-TRANSPORT`, `PUSH-TRANSPORT`). Texts need a phone and `clinician.sms_opted_in`,
    are fitted to 160 characters with a short link (`/s/:code`, `short_link`), and are held during quiet hours (21:00 to 08:00 clinician time). `Notifications:EmailEnabled|SmsEnabled|PushEnabled`
    are on in `appsettings.json` and the seed host. New permission `MessageTemplateManage` (Admin). Endpoints: `message-template`, `outbox/{id}`, `clinician/{id}/message`, `short-link/{code}`.
  - SMS consent and reply-to-claim (2026-10-27): `contact_consent` records each text opt-in and opt-out with the wording version; the clinician sets their own at `/text-messages`
    (staff can read it, never set it). `POST /api/v1/sms/inbound` is the SMS provider webhook (anonymous, rate limited, 8 KB cap, `X-Sms-Secret` against `Sms:InboundSecret`, idempotent on `messageId`;
    stub `SMS-INBOUND-SIGNATURE`) and writes `sms_inbound`. Keywords STOP/UNSUBSCRIBE (one confirmation), START, HELP, YES/Y or `YES <code>` (books or requests through the normal `Claim`/`Request`, eligibility
    re-run; a taken shift answers "just taken"), NO. An unknown number is logged and nothing else happens. Offer texts end "Reply YES to book" or "Reply YES to request".
  - Clinician's phone (2026-10-27): `/phone` shows a clinician's texts, emails and pushes from the outbox (polled every 3 s) and a composer that texts as them through the same `sms_inbound` path, so YES books on screen. New permission `PhonePreview` (Admin, AccountManager, Scheduler); `Demo:PhonePreviewForEveryone` (dev config only) opens it to every signed-in account for demos. Endpoints `phone`, `phone/{id}`, `phone/{id}/reply`.
  - Value (2026-10-27): `Features/Value` adds savings against the facility's own baseline (`facility_cost_baseline`, latest row on or before the shift's local date, never
    guessed: a role with none is listed and its shifts are left out), spend against monthly budgets (`facility_budget`) with a projected month-end, and a non-blocking budget check used by the
    post-shifts screen. New permissions `ValueView`, `BaselineManage`, `BudgetManage`. Seed: `MockDataValue.cs`.
  - Analytics (2026-10-27): `Features/Analytics` has pure calculators in `Utilities/` (`FinancialCalculator`, `FillRateCalculator`,
    `TimeToFillCalculator`, `IncentiveEffectCalculator`, `ReliabilityCalculator`, `UnmetDemandCalculator`, `SupplyDepthCalculator`, `OfferFunnelCalculator`,
    `ClinicianPoolCalculator`) over plain `ShiftFact`/`BookingFact` records, a thin `AnalyticsService` and `AnalyticsFactSource`, and nine `GET /analytics/*`
    endpoints (`AnalyticsView`; pay cost and margin only with `MarginView`, held by Admin and AccountManager, otherwise the fields are null). Each report loads the
    period's rows into memory, which is fine for one agency at six months of volume and is the first thing to change at ten times that (push the grouping into SQL).
    Billed hours are scheduled minus the unpaid break until sign-off exists (step 39); platform fees are zero until float pool bookings exist (step 33).
    `shift.filled_timestamp`, `shift.eligible_count_at_post` and `shift_view` feed it. The supply-depth live check runs the eligibility engine over up to 100
    open shifts per request. `GET /report/fill-rate` keeps its shape and permission and calls the same calculator.
  - Reliability scores are recalculated in a second save after the booking event (a crash between leaves a stale score); reminders and Timesheets
    pushes happen before the save marks them; some N+1 queries (timesheet push, lifecycle job, bulk shift posting); two services swallow exceptions.
  - Routes are built from `ControllerMainPath` (section 15), except `FacilityPreference`, `ShiftBooking`, `ShiftEscalation` and `SmsInbound`, whose actions carry
    sub-paths of their own; nested-resource controllers are flat (not under `Controllers/<Parent>/`); `GetNotifications` takes
    two loose query parameters; `shifts-for-me` is plural.
  - Entities: `RateCard`, `ClinicianCredentialSnapshot`, `CredentialDocument`, `FacilityBudget`, `FacilityCostBaseline`, `FloatPoolMember` and `ShiftView` use `DateOnly`
    (section 3 says UTC `DateTime`; changing it needs a migration); `Booking.SourceRequestId` has no index; several unnamed `[Indexed]` attributes
    (26 across the entities; naming them renames the indexes, so it needs a migration); no query-performance interceptor. Fixed 2026-10-28: every entity now has a nested
    `MaxLengthValues` (empty where it has no string columns), `StoredDocument` has an `internal set` key and a constructor, and writes use `_context.AddItem(...)`.
  - Wire models: ten `DateTime` properties remain in models (`OnboardedUtc`, `UploadedUtc`, `ReviewedUtc`, `RequestedUtc`, `PaidUtc`, `RecordedTimestamp`, `At`, `Timestamp` x2, ...); section 9
    wants `LocalDateTime`, which changes the swagger contract, `openapi.json` and the website types in the same commit.
  - Build and queries (2026-10-28, not yet compiled): `src/Directory.Build.props` suppresses NU1902 and NU1903 (section 2). Free-text search uses `DbExtensions.WhereContainsCi`
    (ILIKE over a `C`-collated column); `.ToLower()` on a column cannot run against the case-insensitive ICU collation. The filter ladders in Audit, Outbox, Report and Shift use `WhereNotNull`.
  - `ThrowIfExistsAsync` replaces the plain `AnyAsync` then throw in Booking, Clinician, Facility, Rating, RateCard, Swap and User (2026-10-28, not compiled). Conditional state checks
    (status or time guards) still `throw new EntityExistsException` inline; check-then-insert races surface as 500, not 409.
  - Recurring jobs: see deviations 8-9.
  - Website redesign (2026-10-25): Overview is rebuilt with KPI tiles, a facility table sorted by fill rate and a paged, role-filtered
    unfilled list grouped by day. The Fill board has compact cards in five columns, an actions menu, search, a rating
    dialog (1-5 stars, was a fixed 5) and drafts in a table. Both shift detail pages use shared heading, facts and rates panels (bill/pay spread; the incentive
    is shown apart because its unit is undefined). See the Website `AGENTS.md` for the UI rules.
  - Website: some secondary query failures render nothing; a few reversible-looking actions have no confirm.

**Verified 2026-12-27** (`Nullref.*` 2026.1102.2005): the solution builds, 704 tests pass with `SM_TEST_POSTGRES` set, and
`npm run verify` passes. `charts.test.tsx` uses `toMatchSnapshot` but no snapshot is committed, so those assertions compare
against nothing on a fresh checkout; a run writes `charts/__snapshots__/` (removed afterwards, not committed).

## When you change something

Update the `AGENTS.md` of the project you changed and this file, and keep "Known gaps / verification status" honest: say what was
built, what was run, and what was not.
