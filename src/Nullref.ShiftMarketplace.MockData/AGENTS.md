# AGENTS.md

## What this is

Seeded demo data through the real services (`MockDataHost` builds the service graph).

## Conventions

- **Skeleton:** only the agency staff accounts are created.

## Baselines and budgets (step 26)

`MockDataValue.cs` runs last: every facility gets an agency-rate baseline per discipline from the start of history (LPNs on an overtime figure) with a rise three months in, and every unit
and facility gets a monthly budget (about 10% above what its shifts cost) from the start of history to next month. The unit with the highest spend this month gets a budget 10% below it, so
one unit shows as over budget and the posting warning has something to show.

## Compliance and audit (step 27)

`MockDataCompliance.cs` runs after `SeedValue`: history is written straight to the tables, so it fills what the booking service and the audit pipeline would have recorded. Each booking gets the credentials valid on its shift date; audit events cover the acceptances, postings and cancellations of the last 75 days, attributed to the facility's own manager, plus one baseline-save per baseline by the admin.

## Messages (step 28)

The host turns email, text and push on with the simulated transports. Four clinicians in five have `SmsOptedIn`, seven in ten have a device token, and phones are in international form. `Notify` in `MockDataHistory.cs` writes the log row and, for delivered ones, the
full message in `notification_outbox` rendered from the built-in templates, plus a `short_link` per shift, so "View message" and the clinician's Messages page have real content. A third of the history offers go out as texts.

## Text consent (step 29)

`AddConsentHistory` in `MockDataGenerator.cs` writes a `contact_consent` grant (in the app, 75 days or more before the history starts) for every opted-in clinician, and a grant followed by a STOP for one in ten of the others; the rest never opted in.

## Known gaps / verification status

- Built and tested on 2026-10-25 (.NET 10 SDK, PostgreSQL 18): `dotnet build` and `dotnet test` on the whole solution pass. Counts and the open gaps are in `../AGENTS.md`.
- The seed goes through the real services (standards section 23 prefers DataStorage-only for a single tenant): a deviation, kept so the data obeys every rule. The recent weeks (`PastDays`, 14) go through the services day by day; everything older, from the first of the month six months back, is written directly in its final state by `MockDataHistory.cs` (shifts at every ending, bookings, check-in/out, ratings, reliability events, notification rows; nights, weekends and winter fill less; every facility-month has completed, unfilled and cancelled shifts). History also records what analytics needs: `eligible_count_at_post` (thin supply fills less), `filled_timestamp` (first booking), shift views, offers and, at request-mode facilities, requests; about one clinician in ten is new and one in ten has lapsed. The whole seed took about 195 s on PostgreSQL 16 (history 23 s): about 6,500 shifts, 15,000 shift views and 40,000 notification rows. `SM_SEED_VERBOSE=1` prints the rule exceptions it suppresses. It guarantees all 7 shift statuses and all 6 booking statuses appear.

## Escalation plans (step 31)

`MockDataEscalation.cs`: three facilities in four (by name order) run the suggested plan (favourites, float pool, agency, widen 50%, +$50 incentive capped at $150, alert), the rest keep it off. Then `IEscalationEngine.AdvanceOpenShifts(recordOnly: true)` writes the steps already due on every open shift as `is_history` events, with their real effect on the shift (radius, incentive) and real audience counts, and no messages. It runs before `SeedValue` so budgets include the incentives. Costs a few minutes on the full seed.

## Float pools (step 32)

`MockDataFloatPool.cs` runs after the history is simulated and before `SeedEscalation`: up to four of the clinicians with the most completed shifts at each facility join its pool (every unit), and their bookings there become `FacilityFloatPool`. One member of every second facility has left. Facilities keep the default $3 fee and 30 minute wait.

## Earnings (step 35)

`MockDataEarnings.cs` runs after `SeedFloatPool`: every agency shift that ended between three weeks and a day ago is signed off (the latest are still waiting), one clinician in four has taken pay early on their oldest unpaid shift, and about two thirds have their own card digits. The demo clinician (the persona, see step 41) keeps card 4242 and has shifts ready for instant pay.

## Swaps and favourite facilities (step 36)

`MockDataSwaps.cs` runs after `SeedEarnings`: every second facility (by name) approves swaps; two upcoming bookings the demo clinician is eligible for are offered by colleagues (one with a note), a handful more are offered around the facilities, and each approving facility has one swap taken by an eligible colleague and waiting for the facility manager. A third of the clinicians, and the demo clinician, have starred the facility they have worked at most.

## Onboarding and credential documents (step 37)

`MockDataCredentialDocuments.cs` runs after `SeedSwaps`: every clinician is marked onboarded except `casey.newhire@example.com` (password as the others), who lands on the wizard. About one certification in nine now expires within 90 days (so the radar has rows). Clinicians whose certification runs out within 60 days have uploaded a renewal: ten waiting for review, four approved (the snapshot is renewed) and two turned down with a reason. The files are small valid PDFs in `stored_document`.

## Arrival details and threads (step 38)

`MockDataShiftDay.cs` runs after `SeedCredentialDocuments`: every unit gets arrival instructions, parking and a person to ask for, every facility an orientation note, and the demo clinician's next bookings get a short thread with a facility user. Orientation needs no seeding; first-time clinician and facility pairs show it by themselves.

## Check-in places and sign-off (step 39)

`MockDataSignOff.cs` runs after `SeedShiftDay`: every check-in and check-out gets a place near the facility (about 4% and 2% beyond the radius), shifts worked more than 48 hours ago are signed off (about 12% by the sweep with an audit event, a few with adjusted hours and a note, `TimesheetPush` rows marked Sent), and the last two days of shifts are left waiting so the sign-off screen has rows.

## Demo anchors and the persona (step 41)

`MockDataDemo.cs` holds what the product video needs, and the seed prints it as `Demo anchor:` lines. `SeedPersonaShift` runs right after the history is simulated and before the float pool, earnings and swap seeds, which all treat the persona as the demo clinician (the old hard-coded email is gone). The persona's sign-in is renamed to the fixed `demo.nurse@example.com` (`MockDataDemo.DemoClinicianEmail`) so the website's `/demo` page and the video can sign in as her without a lookup. The persona is the text-opted-in ICU-eligible nurse living within 30 miles of Cedar Ridge Health with the most worked shifts still waiting for payroll (so she has pay ready for instant pay); she is booked, through the real request and accept path, on a Cedar Ridge Health ICU shift that starts 20 minutes after the seed (check-in opens 30 minutes before). She is kept out of the float pool so her shifts stay agency work. `SeedDemoAnchors` runs before `SeedEscalation`: a Pacific Coast Regional ICU shift is posted 3.5 hours before the seed so it is already past the first escalation steps. `SeedDemoNight` runs after `SeedEscalation` so its offer is the last text the persona has: a Cedar Ridge Health ICU night more than a day away, posted at the seed with the required years in the unit raised until at most eight nurses qualify (the persona among them), and set to instant book so one reply YES books it (the facility's other shifts stay request mode). These anchors are time-relative: re-seed right before capturing the video.

Other step 41 changes: float pools have 10 to 20 members per facility (two have left at every second facility); escalation runs the suggested plan everywhere except Harbor View Medical (a conservative plan: favourites, everyone after four hours, an alert, cap $50) and Gulf Breeze Hospital (off); about 1% of notifications are `Failed` and now have an outbox row with the failure reason; twelve credential documents wait for review, four were approved and two turned down; two certificates expire in 7 days, two in 30 and two in 58 with no upload yet.
