# Step 1: decisions and findings

Written before any code, to verify assumptions. Date: 2026-10-24.

## D1-D12

All twelve are adopted **as recommended** (table in `decisions.md`). The recommendations were the only
position on the table when this was written; nobody has argued against any of them. **Please
confirm** - D1 (worker model) and D4 (claim mode default) are the two most worth a second look.
See `worker-model.md` for D1.

| # | Decision | Adopted as | Notes |
|---|---|---|---|
| D1 | Worker model | W-2 per diem, `WorkerTypeConstants` stored | Legal review needed before launch (`worker-model.md`). |
| D2 | Tenancy | Single tenant, `ContextBase` | Standards section 7 skipped. |
| D3 | Who signs in | Agency staff (Admin, Scheduler, AccountManager, Viewer), facility users (FacilityManager, FacilityScheduler), clinicians | Seven roles in `UserRoleConstants`. |
| D4 | Claiming | Per-facility `ClaimModeConstants`: `Request` (default) or `InstantBook` | |
| D5 | Eligibility | Every requirement must hold; evaluated at notification, at claim and 24 h before the shift | Pure core in `EligibilityService.Evaluate`. |
| D6 | Double-booking | One transaction; filtered unique index on the shift's active booking plus a clinician-overlap check | Unique indexes must be fluent here: `[Indexed(isUnique: true)]` builds a NON-unique index in `Nullref.EFCore.Extensions` 2026.922.700 (same finding as Timesheets and locumtenens). |
| D7 | Time | NodaTime `Instant` start/end plus the facility's `DateTimeZone`; entity columns are UTC `DateTime` | Overnight and DST shifts are tested. |
| D8 | Rates | Bill and pay rate per shift, a separate visible incentive, defaults from `rate_card` | Money columns are `numeric(12,2)`, USD only. |
| D9 | Cancellations | Windows per facility, stored data | Late clinician cancel and no-show write `reliability_event`; a late facility cancel writes a fee line. |
| D10 | Notifications | `INotificationService`: log-only, email, push; kill switches `Notifications:PushEnabled` and `Notifications:EmailEnabled`, both off by default | No SMS. |
| D11 | Mobile | Phone-first responsive web | Flutter later. |
| D12 | Ports, pins | API `6290`, website `5734`; `Nullref.*` 2026.922.700, MediatR 11.x | Ports not checked against what is running locally. |

### Additions to the data model

Two tables the plan implies but does not list in section 3:

| Table | Why |
|---|---|
| `device_token` | D10 says push uses the locumtenens `DeviceToken` pattern; that needs a table. |
| `facility_user` | D3 gives facility users sign-in; a facility user must be tied to exactly one facility so the service can scope what they see (step 4 resource checks). `clinician` gets the same optional `AppUserId` link Timesheets uses. |

## Credential Vault (what the eligibility gate asks for)

Credential Vault is implemented in `C:\code\credentialvault` (its `docs/sources.md` and plan
section 3 were read); no hosted instance of its API is known to this project, so the local
stand-in is used (D5 / step 18). `ICredentialStatusProvider` needs, per clinician and date:

| Needed | Source field |
|---|---|
| Credential kind | Credential Vault `credential.type` -> `CredentialTypeConstants` (state license, multistate license, BLS, ACLS, PALS, NRP, TNCC, exclusion check) |
| Issuing state | `credential.state` (two-letter code; null for a national certification) |
| Expiry | `credential.expiry date` - eligibility compares it to the **shift's date**, never to today |
| Status | `credential.status` -> `CredentialStatusConstants` (Current, Pending, Expired, Revoked, Excluded) |
| Exclusion | `exclusion_check` outcome (`Clear`, `Listed`, `ManualReviewNeeded`): anything but `Clear` blocks |

The stand-in's `clinician_credential_snapshot` table has exactly those columns, so swapping the
provider is a configuration change and one migration that drops the table.

## Timesheets (what a completed booking pushes)

Timesheets is implemented in `C:\code\timesheets` (its `docs/step-1-decisions.md` and plan were read). A
completed booking becomes a **one-shift assignment**. Fields the push must carry, mapped to
Timesheets' `assignment`, `rate_card`/`rate_line`, `shift_entry`:

| Timesheets field | From this project |
|---|---|
| Clinician (NPI, name, worker type, email) | `clinician` |
| Facility (name, time zone) and external reference | `facility`; `ExternalSource = "ShiftMarketplace"`, `ExternalReference = booking id` |
| Assignment start and end date | the shift's local start and end date in the facility's zone |
| Overtime rule | `Weekly40` for a W-2 clinician (Timesheets' federal rule) |
| Pay and bill rate (regular) | `shift.pay_rate`, `shift.bill_rate` |
| Incentive | a separate line (not folded into the base rate) |
| Shift entry | start and end `Instant`, unpaid break, unit, shift type |
| Cancellation fee (facility cancelled inside its window) | a billable line with its own description |

Timesheets has no endpoint made for marketplace bookings: its assignment creation is a staff-authenticated
call (and its phase 4 import reads HireHub and locumtenens, not this project). The push is therefore written
behind `ITimesheetsGateway` (queued, never throws) with a **log-only stand-in**; confirming a
completed booking arrives and is approved there is step 18 and stays open until Timesheets has an
endpoint for it.

## License Planner and compacts

`C:\code\locumtenens\PLAN-license-planner.md` is a plan only: **no licensure-compact entity or code exists
anywhere under `C:\code`** (searched `LicensureCompact` in locumtenens), and the MockData `Resources`
folder has no `Licensing` data. There are therefore no shared tables to call through an `ApiClient`.

**Decision: a seam, not a copy of rules.** Eligibility asks `ICompactRegistry.IsMultistateRoute(
homeState, targetState, date)`. The first implementation reads a small table-shaped resource under
`MockData/Resources/Licensing/` that is **mock data, labelled as such**; when the License Planner's
`licensure_compact_member` data exists, the registry is re-pointed at it and the local rows are
dropped. Real member lists change by statute and are not hard-coded here. Compact semantics follow
License Planner LP-D3: only a *multistate license* (Nurse Licensure Compact) makes a home-state
license valid in another member state; a practice privilege or expedited route does not by itself
make a clinician eligible to be offered a shift.

## Certifications (per unit type)

Required certifications default per unit type; a facility can add to them on any shift (a shift
stores its own requirement list). The supported set is `CertificationConstants`.

| Unit type | Default certifications |
|---|---|
| Med-Surg | BLS |
| ICU / CCU | BLS, ACLS |
| ER | BLS, ACLS, PALS, TNCC |
| Pediatrics | BLS, PALS |
| NICU | BLS, NRP |
| Labor and delivery | BLS, NRP |
| Telemetry / step-down | BLS, ACLS |
| OR / PACU | BLS, ACLS |
| Respiratory therapy (any unit) | BLS, ACLS, plus NRP in a neonatal unit and PALS in a pediatric unit |
| Physical therapy (any unit) | BLS |

These defaults are the author's reading of common facility practice, **not** a regulatory list:
facilities set their own. They live in data (`Infrastructure/UnitCertificationDefaults`) so they can
be changed without touching the eligibility engine.
