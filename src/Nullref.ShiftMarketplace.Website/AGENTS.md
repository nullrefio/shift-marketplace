# AGENTS.md

## What this is

The React 18 + Vite + TanStack Query website (standards section 26). Dev server on port **5734**, `strictPort` on. It talks to the API on 6290
through the Vite proxy (`/api`). Phone-first for clinicians; facility and agency pages are desktop-friendly.

## Rules

- All data access goes through `src/lib/queries.ts` (one `queryKeys` factory); the only `fetch` is in `src/lib/api.ts`.
- **Wire types come from the contract.** `openapi.json` is written by `WebsiteApi.Tests/ApiSpecTest`; `npm run api:types` turns it into
  `src/lib/api-schema.d.ts`; `src/lib/api.ts` aliases those types. Never hand-write a wire type. `npm run api:types:check` fails when the
  generated file is stale. After an API change: run the API tests, copy the new `openapi.json`, run `npm run api:types`.
- The query-string filter is camelCase in the client (`CamelKeys<...>` in `api.ts`); ASP.NET binds it case-insensitively.
- Irreversible actions go behind `ConfirmDialog` with the real consequence in words. A 401 or 423 signs the user out, in one place (`AuthProvider`).
- Colours are CSS tokens only (ESLint enforces it). `StatusBadge` is the one source of status wording.
- **Data pages use the shared data-page classes in `index.css`** (redesign of 2026-10-25, started with `Overview`): `page-head`, `kpis`/`kpi`
  (`kpi-alert` for the figure that needs action), `panel` + `panel-head`/`panel-foot` around a flush `data-table`, `meter` (fill rate;
  `meter-low` under 66%, `meter-high` from 80%), `mixbar` with `mix-completed`/`mix-booked`/`mix-open`/`mix-unfilled`, `legend`, `chips`/`chip`
  (`aria-pressed` filters), `count`, `btn-sm`. Chart colours are the `--color-chart-*` tokens, defined for both themes. Bars always carry an
  `aria-label` with the numbers and the numbers also stay in a table column, so colour is never the only carrier.
- **Fill board classes:** `page-eyebrow`, `page-tools`, `strip`, `board-wrap` > `board` > `board-col` (`board-col-head`, `dot-<column>`,
  `board-empty`, `board-more`) > `shift-card` (`tags`/`tag`, `person` + `avatar`). Card actions that change a shift sit in a `details.menu`
  ("⋯"); one primary action stays on the card. Each column is a `region` named by its heading, which carries the count for screen readers
  (`Done (14)`); the live e2e spec finds the Done column that way. `btn-sm` keeps the primary colour when combined with `btn-primary`.
- **Shift detail pages** (`/board/:id` = `ShiftRequests`, `/shifts/:id` = `ShiftDetail`) share `ShiftHeading`, `ShiftFacts` and `ShiftRates`
  from `components/ShiftSummary.tsx` (the old `ShiftSummary` definition list is gone), laid out in `detail-grid` (`detail-aside` + `detail-main`).
  `ShiftRates` shows bill, pay and their spread per hour and over the paid hours, each only when the API sends it. The incentive is its own line
  and is never folded into the spread: whether it is per hour or per shift is not defined anywhere (D8 only says "separate, visible").
  `Meter` (0-100 bar plus number; fill rate 66/80, reliability 60/90) and `Avatar` (initials) are shared components. There is no "offer shift
  to a clinician" endpoint, so the candidates table has no Offer button.
- **Header (plan step R1):** `top` > `top-inner` keeps the header in the same 80rem column as `main`; the user shows as `user-chip`
  (Avatar, name, humanized role) and Sign out is `btn btn-sm`. `.btn-icon` alone does not remove `.btn` padding (declaration order);
  `theme-toggle` sets `padding: 0`, so any new icon-only button needs the same.
- **Form classes (plan step R2):** forms sit in a `panel`; fields in `form-grid` inside `panel-body`; the submit row is `form-actions` (right-aligned, top border). `segmented` is a `div[role=group]` of `button[aria-pressed]` with joined borders; `inline-check` is a label with a checkbox and its text beside it. Inputs use `--color-border-strong` and the `--color-focus` ring.
- **Redesign R3-R10 (2026-10-25):** built without a browser; only typecheck, ESLint and Prettier ran. New classes: `card-grid`, `day-group`/`day-label`,
  `shift-card-link`, `shift-card-pay` (card lists), `week-grid`/`tag-window`/`tag-remove` (availability), `day-picker`, `empty-title`. `Card` is deleted: use `panel`.
  `ShiftHeading` takes `as="h2"` when the page has its own `h1`. Notifications now confirm before a channel is turned **on**. R11 and R12 are still open.
- **Loading states are skeletons, not spinners** (`components/Skeleton.tsx`, classes `sk-*` at the end of `index.css`). `Bone` is the one primitive;
  the `*Bones` pieces reuse the real layout classes (`panel`, `kpi`, `shift-card`, `data-table`) so nothing jumps when data lands; `Loading` wraps a
  skeleton in a polite `role="status"` region and holds it back ~120ms so fast responses never flash one. A new page that fetches adds a
  `<PageName>Skeleton` there and returns it for `isPending`; a table that loads inside a panel with its own heading uses `PanelTableSkeleton`.
  `Suspense` for lazy pages now lives in `Layout` (around the `Outlet`), so the header stays up while a route loads. `Spinner` in `ui.tsx` is no longer used.
- `main` is 80rem wide (was 64rem) so desktop tables fit; narrow forms keep `.narrow`.
- The API's `filled` count includes completed shifts, and fill rate is filled / (filled + unfilled). The Overview total uses the same rule; the
  mix bar's "booked" segment is `filled - completed`.

## Commands

```
npm ci
npm run verify        # typecheck, lint, format:check, test (Vitest), build
npm run dev           # http://localhost:5734
npm run test:e2e      # Playwright, needs the API seeded and running (see ../AGENTS.md)
```

`.prettierrc.json` has `endOfLine: auto` because the repo is CRLF (`.gitattributes`).

## Charts (`src/components/charts/`)

In-house SVG, colours from `--chart-1..4`, `--chart-grid`, `--chart-axis` in `index.css` (light and dark). `LineChart`, `BarChart` (vertical/horizontal/stacked, grouped), `Histogram`, `Heatmap`, `Funnel`, `Sparkline`. Each takes a `summary` (the `aria-label`) and renders a visually hidden table of its data; formats (`currency`, `percent`, `hours`, `count`) live in `chartFormat.ts`. Import from `components/charts`. Snapshot and format tests are in `charts.test.tsx`.

## Executive overview (step 25)

`/overview` (`pages/ExecutiveOverview.tsx`, needs `MarginView`: Admin and AccountManager) is the executive view: KPI row with sparklines and change vs the previous period, charts from `components/charts`, unmet-demand heatmap, shifts at risk (first 10), incentive sentence, offer funnel, reliability tables. Everything comes from `/analytics/*` through the hooks in `lib/queries.ts`; the period maths is in `lib/periods.ts` and the derived text in `lib/executive.ts` (both unit tested). The old operational overview is `/ops` (`pages/Overview.tsx`, `ReportView`); `Home` sends Admin/AccountManager to `/overview` and others to `/ops`. Pay cost and margin are `null` for roles without `MarginView`, so the margin KPI and chart are hidden for them. No time-to-fill sparkline: the API has no monthly cut for it.

## Facility value (step 26)

`/value` (`pages/Value.tsx`, `ValueView`): savings this month, quarter and year to date against the facility's own baseline, fill rate, time to fill, favourites' share of hours, no-shows, and spend against budget per unit with a projected month-end (`.spendbar`). With a role that has no baseline it says so and does not estimate. `/facilities` (`pages/FacilityAdmin.tsx`, `BaselineManage`, so Admin and AccountManager) has the tabs "Rates and baseline" (rate cards read-only, `BaselineEditor`) and "Budget"; `BudgetEditor` is also on the Value page for anyone with `BudgetManage`. `PostShifts` asks `/value/budget-check` whenever the shift changes and shows `.budget-warning` beside the summary; it never disables Post. Logic is in `lib/value.ts` (tested); the facility picker for agency staff is `lib/useFacilityChoice.tsx`.

## Business review, compliance export and audit log (step 27)

`/reports/business-review[/:facilityId/:month]` (`pages/BusinessReview.tsx`, `BusinessReviewView`): one printable page for a month (`@media print` hides the header and the tools via `.no-print`;
`.print-only` shows a title). Print, Download PDF (`api.download` sends the bearer token and saves the blob) and Email to facility (behind a confirm dialog). The default month is the last full
month (`lib/reviewMonth.ts`). There is no forecast section until step 34. `/compliance` (`ComplianceExport`) lists worked shifts in a date range with the credentials valid on the shift date
and downloads the CSV; a booking made before the check was stored says so rather than showing credentials. `/audit` (`AuditView`) filters by date, area and text, pages 50 at a time and exports the same filter.

## Messages, templates and the message viewer (step 28)

`/messages` (`pages/Messages.tsx`, `ShiftClaim`): a clinician's own messages by channel, with "View message". `/notifications` (staff) now shows the channel as an icon and word, `Queued` and `Delivered`, the text-message
switch and "View message" for every row that reached the outbox. `/settings/messages` (`pages/MessageTemplates.tsx`, `MessageTemplateManage`) edits the wording per message and channel with the merge fields, a live
preview (debounced call to the preview endpoint) and a 160-character counter for texts. `/s/:code` (`pages/ShortLink.tsx`) opens the shift from a text message's link. `components/MessageDialog.tsx` shows an email in a
sandboxed frame (`sandbox=""`, no scripts), a text as a bubble and a push as a card. Nothing on screen says "simulated" (S4).

## Clinician's phone (step 30)

`/phone` (`pages/PhonePreview.tsx`, `PhonePreview`, and every signed-in account in a demo build: `RequirePermission demo`, `LINKS[].demo`, `demoLoginEnabled()`; the API makes the real decision). Pick a clinician (from `GET phone`, not the staff clinician list, which a demo persona cannot read), see `components/PhoneFrame.tsx`: Messages (the thread, polled every 3 s, with a composer that posts `phone/{id}/reply`), Mail (inbox, an email opens in a sandboxed frame) and Notifications. Typing YES books or requests the last offered shift. Labelled "Clinician's phone"; no stub wording.

## Escalation plan (step 31)

`/settings/escalation` (`pages/EscalationSettings.tsx`, `EscalationManage`, nav "Escalation plan"): the facility's plan as an ordered list of steps (move up and down, remove, add the ones not yet used), each with hours after posting and hours before the start (blank for none; whichever comes first) and an amount for "widen the radius" and "add an incentive", the incentive limit, and a switch to run the plan. `lib/escalation.ts` holds the action list, the hours-to-minutes conversion and the plain-words timing line (tested). `components/EscalationTimeline.tsx` is the panel on the fill board's shift page (`ShiftRequests`): posted, each step that ran (with how many it reached) and each still planned (filled steps solid, planned hollow, and the words "Planned for" so colour is never the only signal), and "Filled" with the step it followed. It renders nothing for a shift whose facility has no plan. The Overview has a "Filled at which step" bar panel.

## Text messages (step 29)

`/text-messages` (`pages/TextMessages.tsx`, `ShiftClaim`, nav "Text messages"): the clinician's own consent. A mobile number, the versioned wording as a checkbox they must tick to turn texts on or change the number, "Turn off text messages", and `components/ConsentHistory.tsx` listing every earlier choice (in the app or by replying to a text). Staff cannot set consent, so there is no staff page; the API lets them read it (`GET clinician/{id}/sms-consent`). Onboarding (step 37) should reuse the same form.

## Known gaps / verification status

- Redesign status (2026-10-25): **Overview**, **Fill board**, the **board shift detail** (`/board/:id`) and the **header** (R1, also checked at 375px) are done and were checked in a
  browser at 1440px, in light and dark, against the seeded API as the agency admin. Not opened in a browser: the facility-manager view of the
  board and the clinician `/shifts/:id` page (restyled with the same components; typecheck and build only). Pages R3-R10 were restyled afterwards but have never been opened in a browser; the target designs are the "Shift Marketplace Redesign" canvas. The
  `e2e-screenshots/` folder predates the redesign. `prettier --check .` flags `package.json` and `playwright.config.ts`; that predates this work.
- On 2026-10-25: `typecheck`, `lint`, `format:check`, `test` (32 Vitest tests) and `build` pass; `api:types:check` passes.
- **Playwright** has been run against the local stack: `npm run test:e2e` (live project, includes the shift-day flow) passes. Screenshot walks (`npm run test:e2e:screens`) open every header menu.
- List endpoints answer with a page (`items`, `totalItems`, ...). `Pager` (in `components/ui.tsx`) is the footer for a server-paged list (Overview unfilled list, Notifications);
  screens that group or search a whole window (fill board, my schedule, shifts for me, eligibility explain) ask for `MAX_PAGE_SIZE` and show `PartialListNote` if there is more.
- The clinician "shifts for me" page is a list; the map view is not built.
- Some pages show nothing when a secondary query fails (`ShiftDetail` eligibility, `FillBoard` facilities, `PostShifts` units). Claim has no confirm (notification switches now confirm when turned on).
- Ports 6290 and 5734 appear as fallbacks in `vite.config.ts`, `scripts/fetch-openapi.mjs`, `playwright.config.ts` and the e2e spec.

## Float pool (step 32)

`/float-pool` (`pages/FloatPool.tsx`, `FloatPoolManage`, nav "Float pool"): who is in the pool with units, shifts and hours worked, an invite form (email plus the units they cover; blank means all), the minutes the pool has a shift to itself, and those who left. `lib/floatPool.ts` holds the wording (tested). The Value page notes the hours filled by the pool and what they saved; the Overview revenue card notes the platform fees on pool hours.

## Recommended incentive (step 33)

On `/post`, under the incentive field, `components/RecommendedIncentive.tsx` (`RecommendationNote`) shows the recommendation for the shift being posted (the first day for a week): the amount, the fill rates with and without it, and "Based on N similar shifts at <facility>" or "across all facilities". "Apply recommendation" fills the incentive (and a default note when empty); nothing is applied until clicked. It says "Rate card" when there is too little history.

## Forecast (step 34)

`components/ForecastPanel.tsx` is the "Next month" panel on `/value` (for anyone with `ShiftPost`): one table per week of expected shifts by unit and shift type for each weekday, with the likely range, and a "Post from forecast" link that opens `/post?unitType=&days=&from=&to=&positions=`. `PostShifts` reads those parameters (days beyond the usual 14 appear as chips too); nothing is posted until the manager does it. `lib/forecast.ts` holds the grouping, link and wording (tested). The executive Overview has an "Expected shortfall" panel (`useAgencyForecast`): per week, the biggest gap such as "5 evening RN shifts".

## Earnings (step 35)

`/earnings` (`pages/Earnings.tsx`, `ShiftClaim`, nav "Earnings"): this week, this month and year to date, what is coming up, every shift with hours, rate, incentive, pay and stage, and an Instant pay panel. "Get paid now" opens a confirmation with a checkbox per shift (all ticked), the amount, the flat fee, what the clinician receives and the card it goes to. `lib/earnings.ts` holds the amounts and wording (tested); the status words live in `StatusBadge`.

## Swaps and favourite facilities (step 36)

On `/schedule` a confirmed booking's menu has "Offer this shift" (with an optional note) or "Take the offer back"; a card shows where the offer stands and a "Waiting for approval" panel lists swaps the clinician took that the facility has not approved. `/shifts` starts with `components/SwapBoard.tsx` `SwapOffers` ("Offered by colleagues", Take this shift with a note on whether the facility must approve); the "★ My favourite facilities" chip and tag use the clinician's own stars (the old "Favourite" tag, which meant the facility favours the clinician, now reads "Asked for you"). `/my-facilities` (`pages/MyFacilities.tsx`, nav "My facilities") stars and unstars facilities. The Fill board shows "Swaps waiting for you" (`SwapApprovals`) with Approve and Decline, and Facilities has a "Shift swaps" setting (`FacilityManage`) for `swapNeedsApproval`. Wording lives in `lib/swap.ts` (tested).

## Onboarding and credentials (step 37)

A clinician who has not finished setup (`me.onboardedUtc` null) is sent from `/` to `/onboarding` (`pages/Onboarding.tsx`) unless they chose "Do this later" (session flag `ONBOARDING_SKIPPED`). The wizard has five steps: about you, where you have worked, availability and text messages (these two link to their own pages and are optional), and credentials. "Finish setup" is enabled when the API says the required steps are done. `/credentials` (`pages/MyCredentials.tsx`, nav "My credentials") and the wizard share `components/CredentialUpload.tsx` (upload a PDF, PNG or JPEG up to 5 MB as base64, see each upload's status, open the file). Staff: `/credentials/review` (`ClinicianManage`: tabs Waiting, Approved, Rejected; open the document, correct the expiry, approve or turn down with a reason) and `/credentials/expiring` (`ClinicianView`: 30/60/90 day buckets, discipline filter, booked shifts at risk). Wording and file checks live in `lib/onboarding.ts` (tested).

## Arrival details and messages (step 38)

`components/ArrivalDetails.tsx` shows how to get in, parking, who to ask for and (on a first shift) the facility's orientation note on a confirmed booking in `MySchedule`. `components/ShiftThread.tsx` is the conversation (`ThreadToggle` loads it only when opened, polling every 20 s) and is on both the schedule card and the board card. `FacilityAdmin` has an orientation note and per-unit arrival forms. The facility PUT replaces the whole record, so `updateFacility` in `lib/api.ts` always sends every field. `lib/shiftDay.ts` holds the pure helpers.

## Check-in location and sign-off (step 39)

`lib/geo.ts` reads one position from the browser (`readPosition`, never throws; a refusal still checks in, without a place) and compares it with the booking's facility coordinates and radius; outside it `MySchedule` asks "You're 1.2 mi from X. Check in anyway?" before sending `acceptOutside`. `/sign-off` (`pages/SignOff.tsx`, `ShiftPost`) lists worked shifts waiting for their hours (approve, or change start and end with a reason) and the last 30 days signed off; `FillBoard` links to it with a count. `FacilityAdmin` has the check-in radius. A completed card on the schedule says whether the hours were confirmed or changed.

## Map view (step 40)

`components/MapView.tsx` is loaded lazily (Leaflet is about 150 kB) and draws pins on OpenStreetMap tiles with Leaflet's imperative API; the map is created once and the pins are replaced when they change. Colours come from CSS classes (`.map-pin-<tone>` in `index.css`), never from hex values, and popup text is set with `textContent`. `lib/mapPins.ts` (tested) groups shifts into one pin per facility and picks the tone: requested, incentive, favourite, then open. `/shifts` has a List | Map toggle with the clinician's home pin and travel-radius ring. The board's "Who could work this shift" panel shows a map of candidate homes only when the API returned home coordinates, which it does for agency staff and not for facility users. Deploy note (step 44): the page needs to reach `tile.openstreetmap.org` (images) and the production CSP must allow it; for heavy use switch to a tile provider with an agreement, since OSM's public tile server is for light use.

## Demo hooks (step 45)

In a demo build (`VITE_DEMO_LOGIN=true`, or any dev build) `/demo` lists the personas (`lib/demoAccounts.ts`: admin, scheduler, accounts, Cedar Ridge Health manager, the ICU nurse `demo.nurse@example.com`) and signs in with one click; the password never shows. "Try the live demo" links go there (`DEMO_ENTRY`), otherwise to `/login`. `data-demo="..."` attributes mark fragile capture targets only (executive KPI tiles `kpi-<label>`, `unmet-heatmap`, `escalation-timeline`, `phone-composer`, `check-in`, `check-out`, `approve-hours`, `get-paid-now`, `persona-<role>`); they change no behaviour. `?freeze=1` (demo builds only) sets `data-freeze` on `<html>` (CSS animations and transitions off) and stops the shift-thread poll; the phone preview poll keeps running.

## UI rules

1. **Tokens only.** Colours come from `var(--color-*)` in `src/index.css`; ESLint rejects hex literals in TS/TSX. A new colour is a new
   token, defined in **both** `:root` and `:root[data-theme='dark']`, and passes 4.5:1 for text.
2. **Reuse before adding.** Use the catalogue below. Add a class only when nothing fits, put it in a commented block at the end of
   `index.css`, and add it to the catalogue in the catalogue below. Never reuse an existing class name for a new
   meaning (`.who` is the header's user block: the people cell is `.person-cell`).
3. **Same behaviour.** A redesign keeps every query, mutation, permission check and `ConfirmDialog`. Do not drop an action, change
   what a button does, or remove a confirm. If a step finds a real bug, fix it in the same step and say so.
4. **No invented data or endpoints.** Show only what the API sends. If the design wants something the API lacks (the canvas's "Offer
   shift" button, a "starts in" countdown for unfilled shifts), leave it out and record why. Missing values show `-`, never a guess.
5. **Colour is never the only signal.** Bars and meters carry an `aria-label` with the numbers, or the number sits beside them.
   `StatusBadge` stays the one source of status wording.
6. **Accessible markup.** Real `<button>`, `<a>`, `<label>`; one `<h1>` per page; tables have `<th scope="col">`; icon-only buttons have
   `aria-label`; sections are `aria-labelledby` their heading.
7. **Phone-first for clinicians.** `/shifts`, `/shifts/:id`, `/schedule` and `/availability` must work at 390px wide: no page-level
   horizontal scroll, tables either scroll inside `.table-wrap` or become cards .
8. **Shift times are the facility's wall clock.** Use `ShiftWhen`, `formatDay`, `formatTime`, `zoneAbbreviation`; never `new Date()` on a
   shift time. Group by `start.slice(0, 10)`.

## Class and component catalogue

**Components** (`src/components/`)

| Component                                                                 | Use                                                                                                                                                  |
| ------------------------------------------------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------- |
| `Meter`                                                                   | 0-100 value as bar + number. `low`/`high` set amber/green bands (fill rate 66/80, reliability 60/90).                                                |
| `Avatar`                                                                  | Initials circle beside a name (decorative).                                                                                                          |
| `ShiftHeading`                                                            | Page heading panel for one shift: status, incentive, "Role · Unit", when · where. Optional `actions`; `as="h2"` when the page has its own `h1` (R5). |
| `ShiftFacts`                                                              | Two-column facts grid for one shift.                                                                                                                 |
| `ShiftRates`                                                              | Bill / pay / spread per hour and per shift; incentive on its own line. Hides lines the API did not send.                                             |
| `ShiftWhen`                                                               | One-line date, time range and zone.                                                                                                                  |
| `StatusBadge`                                                             | Status words, tone and symbol.                                                                                                                       |
| `Button`, `Field`, `ConfirmDialog`, `Spinner`, `ErrorState`, `EmptyState` | `ui.tsx`. `Card` was deleted in R10; use `panel`.                                                                                                    |

**Classes** (`src/index.css`)

| Pattern        | Classes                                                                                                                                                                                                                                 |
| -------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Page header    | `page-head` (h1 + `p` subtitle, actions right), `page-eyebrow`, `page-tools` (filters/search/actions)                                                                                                                                   |
| Breadcrumb     | `breadcrumb` (`nav aria-label="Breadcrumb"`, last item `aria-current="page"`)                                                                                                                                                           |
| KPI tiles      | `kpis` > `kpi` (`kpi-label`, `kpi-value`, `kpi-note`); `kpi-alert` for the one that needs action                                                                                                                                        |
| Summary strip  | `strip` (inline figures with `<strong>`)                                                                                                                                                                                                |
| Panels         | `panel` > `panel-head` (h2 + optional `p`, tools right) / `panel-body` / `panel-foot`; `.panel + .panel` spaces itself                                                                                                                  |
| Tables         | `table-wrap` > `table.data-table`; `group-row` for day headers; `num`, `strong`, `muted`, `small`, `nowrap`, `tone-warning`, `tone-success`                                                                                             |
| Bars           | `mixbar` + `mix-completed` / `mix-booked` / `mix-open` / `mix-unfilled`; `legend` + `swatch`                                                                                                                                            |
| Filters        | `chips` > `button.chip[aria-pressed]`                                                                                                                                                                                                   |
| Counts         | `count` (pill beside a heading)                                                                                                                                                                                                         |
| Tags           | `tags` > `tag`, `tag-success`, `tag-warning`, `tag-requested`                                                                                                                                                                           |
| People         | `person-cell` (Avatar + `person-name`), `person` (card footer row)                                                                                                                                                                      |
| Board          | `board-wrap` > `board` > `board-col` (`board-col-head`, `dot-*`, `board-empty`, `board-more`) > `shift-card`                                                                                                                            |
| Menus          | `details.menu` > `summary[aria-label]` + `menu-list` (`menu-danger`)                                                                                                                                                                    |
| Detail layout  | `detail-head`, `detail-sub`, `detail-grid` > `detail-aside` + `detail-main`, `facts`, `rates`                                                                                                                                           |
| Empty / checks | `empty-inline` (icon + title + hint), `checks` with `check-met` / `check-unmet` (+ `sr-only` "Met:"/"Not met:")                                                                                                                         |
| Forms          | `form-grid`, `form-actions`, `segmented` (`button[aria-pressed]`), `inline-check`                                                                                                                                                       |
| Cards          | `card-grid` (auto-fill grid of `shift-card`), `day-group` > `day-label` (day heading), `shift-card-link`, `shift-card-pay`                                                                                                              |
| Week grid      | `week-grid`, `tag-window`, `tag-remove` (removable window tag); `day-picker` (chips fieldset), `empty-title` (h1 in `empty-inline`)                                                                                                     |
| Buttons        | `btn`, `btn-primary`, `btn-danger`, `btn-quiet`, `btn-sm` (keeps primary colour with `btn-primary`)                                                                                                                                     |
| App shell      | `top` > `top-inner` (80rem column), `theme-toggle`, `user-chip` (`Avatar` + `user-meta`: `user-name`, `user-role`). Below 60rem the nav is its own scrolling row; below 30rem the brand text and `user-meta` become screen-reader only. |

Layout: `main` is 80rem wide; `.narrow` (26rem) for single-column forms.
