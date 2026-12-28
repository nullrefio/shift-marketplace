# Decisions

Numbered decisions that the code and `AGENTS.md` files cite. The implementation plans they came from are complete and were
removed on 2026-12-27; their step-by-step text is in git history. Dates and wording are as decided at the time.

## D1-D12 (2026-10-24)

See `step-1-decisions.md` for how each was adopted and `worker-model.md` for D1.

| # | Decision | Recommendation |
|---|---|---|
| D1 | **Worker model** | **The agency employs clinicians as W-2 per diem staff and bills facilities**, the way staffing agencies run per diem today. The alternative, an independent-contractor gig app, carries worker-classification risk that varies by state and is a legal question, not an engineering one. The data model stores `WorkerTypeConstants` so the choice is explicit, but the POC is built and described as W-2 only. |
| D2 | Tenancy | **Single-tenant** (one agency), like locumtenens. Facilities are clients, not tenants. |
| D3 | Who signs in | Agency staff (Admin, Scheduler, AccountManager, Viewer), facility users (Manager, Scheduler), and clinicians. |
| D4 | Claiming | Per facility setting: **instant book** (first eligible claim wins) or **request** (facility picks from the clinicians who asked). Default: request until a facility has worked with the marketplace for a while, then instant book. |
| D5 | Eligibility | A shift is only shown to clinicians who meet *every* requirement: discipline, specialty or unit experience, license valid in the shift's state on the shift's date (including compact routes), required certifications current on that date (BLS, ACLS, PALS…), not excluded, not blocked by that facility, and not already booked at an overlapping time. The check runs at notification, at claim and again 24 hours before the shift. |
| D6 | Double-booking | Claim is a single database operation guarded by a unique constraint on the shift's booked slot plus an overlap check for the clinician, inside one transaction. Two simultaneous claims: one wins, the other gets "just taken". Tested under concurrency on PostgreSQL, not only InMemory. |
| D7 | Time | NodaTime: `Instant` start and end plus the facility's `DateTimeZone`; overnight and daylight-saving shifts tested. |
| D8 | Rates | Each shift carries a bill rate and a pay rate. Facilities may add an incentive to a hard-to-fill shift (a separate, visible line), never a hidden change to the base rate. Rate defaults come from a per-facility, per-discipline rate card. |
| D9 | Cancellations | Configurable windows per facility: a clinician cancelling inside the window, or a no-show, records a reliability event; a facility cancelling inside its window pays a configured cancellation fee line. Rules are stored data, not code branches. |
| D10 | Notifications | `INotificationService` with log-only, email and push implementations. Push uses the locumtenens `DeviceToken` pattern; SMS is out of scope (no consent workflow here). *(2026-10-27: superseded by P5 below; SMS is in scope with a consent workflow.)* Kill switches `Notifications:PushEnabled` and `Notifications:EmailEnabled`, separate, off by default. |
| D11 | Mobile | Phone-first responsive web app for clinicians in the POC; a Flutter app later per the standard's mobile section. |
| D12 | Ports and pins | API `6290`, website `5734`; `Nullref.*` 2026.922.700, MediatR 11.x. |

## P1-P14 (phase 5, 2026-10-27)

| # | Decision | Recommendation |
|---|---|---|
| P1 | **Incentive unit** (open gap in `src/AGENTS.md`) | **Decided 2026-10-27.** A **flat amount per shift**, billed to the facility as a separate line and **passed through 100% to the clinician**. So it adds to revenue and pay cost but not to margin dollars. Analytics report it separately as "incentive spend". |
| P2 | Billed hours | Scheduled hours minus unpaid break, replaced by **signed-off hours** once the facility signs off. Revenue = bill rate × billed hours + incentive + cancellation fee. Pay cost = pay rate × billed hours + incentive. |
| P3 | Revenue "left on the table" | Bill rate × scheduled hours for shifts that ended `Unfilled`, plus shifts cancelled by the facility *because* they were not filled (`CancellationReason = Unfilled`, appended if missing). Labelled "Missed revenue". |
| P4 | Facility savings baseline | Per facility × discipline: **alternative hourly cost** the facility enters (traditional agency rate or overtime rate), with an effective date. Savings = (baseline − bill rate) × billed hours. With no baseline entered, the page asks for one; it never guesses. Seed gives every facility a baseline. |
| P5 | SMS | **In scope**, with a consent workflow (opt-in with disclosure text, STOP/HELP keywords, quiet hours 21:00-08:00 in the clinician's zone, per-day cap shared with the existing offer throttle). Supersedes D10 "SMS is out of scope". Transport simulated (stub `SMS-TRANSPORT`). |
| P6 | Location at check-in | **One reading at check-in and one at check-out**, compared to the facility's coordinates (geofence radius per facility, default 300 m). No tracking in between. Outside the fence: check-in still allowed, flagged for the facility to confirm. Supersedes "no location tracking in the POC" for these two moments only. |
| P7 | Float pool | A clinician can be a **float pool member of one or more facilities** (`float_pool_member`). Pool members are W-2 staff of the facility, paid by the facility: their bookings carry a `WorkerSource = FacilityFloatPool` and **no agency bill/pay** (the platform fee model is P8). |
| P8 | Revenue on float pool shifts | Platform fee per filled float pool hour (`facility.FloatPoolFeePerHour`, seeded at $3). Shows as "Platform fees" in agency analytics. |
| P9 | Instant pay | Clinician requests an advance of up to 70% of pay for **completed, signed-off** shifts not yet paid; flat $2.99 fee. Recorded in `pay_advance`; payout simulated (stub `PAYOUT-PROVIDER`), status `Requested → Paid` within a minute. Does not touch Timesheets' payroll (the advance is a line Timesheets will net off later; stub `TIMESHEETS-ADVANCE`). |
| P10 | Charts | **In-house SVG chart components** with tokens (`LineChart`, `BarChart`, `Heatmap`, `Funnel`, `Sparkline`) rather than a chart library: keeps the bundle small and the token rule intact. Follow the `dataviz` skill for colour and marks. Every chart has a table or `aria-label` with the numbers. |
| P11 | Map | **Leaflet 1.9.4 + OpenStreetMap tiles**, attribution shown, for "shifts for me" and the facility's "who could work this". Alternative: a tile-less SVG "distance rings" view if outside tile hosts are a problem on the deploy server. |
| P12 | History depth in the seed | **Six months of past shifts** (currently four weeks) so trends, forecast, the business review and time-to-fill have shape. Target seed time under 5 minutes; use bulk insert. |
| P13 | Proof-of-concept footer | **Decided 2026-10-27:** remove "this is a proof of concept" from the app footer, the landing page and `documentation/index.html`; keep it in `documentation/tech-docs` and the `AGENTS.md` files.  |
| P14 | Demo video tooling | Same as HireHub: Remotion 4.0.290, playwright-core 1.49.1, Node 22, ffmpeg, Gemini TTS (`Kore`, `gemini-3.1-flash-tts-preview`). Capture against **https://shiftmarketplace.cc** from the cloud workspace, re-seed before and after. |

## Stub rules S1-S7

Simulated integrations are listed in `stubs.md`.

| Rule | Detail |
|---|---|
| S1. One interface, two implementations | Every outside dependency sits behind an interface (`IEmailTransport`, `ISmsTransport`, `IPushTransport`, `IPayoutProvider`, `IDocumentStore`, `IPdfRenderer`). Phase 5 builds the `Simulated…` implementation; the live one is a TODO. Selected by config (`Transports:Email = Simulated`). |
| S2. Simulations do real work | A simulated email or SMS is rendered from its template, addressed, written to `notification_outbox` with its full body, and moves through `Queued → Sent → Delivered` like a real one. The UI reads the outbox, so what the user sees is what the live transport will send. |
| S3. Mark every stub in code | `// TODO(phase5-stub:<ID>): <what the live implementation needs>` at each simulated class and at each call site that will change. One row per ID in `docs/stubs.md` . `grep -rn "TODO(phase5-stub"` lists them all. |
| S4. No stub wording on screen | No user-visible text says *simulated, stub, mock, coming soon, not available, not configured, TODO, demo only*. Error and empty states describe the business situation ("No messages yet"), not the plumbing. The demo capture's guard fails a take if any of these words is visible. |
| S5. Honest `AGENTS.md` | The repo rule still holds: every `AGENTS.md` "Known gaps" lists which features run on a simulated transport. The code and the docs for developers stay truthful; the product and the marketing present the finished product. |
| S6. No invented proof | Marketing copy may describe every feature as available. It does **not** invent customers, logos, testimonials, "trusted by", user counts or measured results ("cut agency spend 32%"). Outcome claims are phrased as what the product does ("shows your savings against agency and overtime"), never as a result someone achieved. |
| S7. Don't say AI | Recommendations and forecasts are statistics on your own history. Say "recommended", "based on your fill history", "forecast". Don't say "AI" or "machine learning". |
