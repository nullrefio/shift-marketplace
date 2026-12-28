# Architecture

.NET 10 backend on PostgreSQL (EF Core, snake_case, one case-insensitive collation), a REST API, and a React website. Single tenant.

```
Domain.Types  <-  Infrastructure  <-  DataStorage  <-  Integrations.{CredentialVault, Notifications, Timesheets, Documents}
                                                      <-  DataStorage.Services.Core  <-  WebsiteApi  <-  Website (via the generated contract)
```

- **Features** live in `Services.Core/Features/<Noun>/{Models,Services,Utilities}`. A service is a `ServiceBase` subclass that gets the caller from
  `_userContextService` (never a parameter) and checks a permission first. Interface methods tagged `[QueryMethod]`/`[CommandMethod]` become MediatR
  requests; controllers only call `_mediator.Send`. Every `*Command` is audited by a pipeline behaviour.
- **Scope** is enforced in the service on top of the controller's `[HasPermission]`: a facility user sees only their facility, a clinician only the
  shifts they are eligible for and their own bookings. A clinician's home coordinates go only to agency staff.
- **Auth** is a locally signed JWT carrying the user id and email only. Roles and permissions are read from the database on each request, so a stale
  token never carries stale authority. Passwords use PBKDF2-SHA256; login and a global limiter are rate limited per client address.
- **Time**: shifts are stored as UTC and with the facility's time zone id; the website shows facility-local times. Overnight and DST shifts are tested.
- **Integrations** are seams that never throw: a credential-status provider, a Timesheets gateway, and the notification service. Notifications go
  through a template renderer to the `notification_outbox`; `OutboxDeliveryJob` hands each row to the email, SMS or push transport chosen by
  `Transports:Email|Sms|Push`, honouring consent, quiet hours (21:00-08:00 in the clinician's zone) and the daily cap. Inbound texts arrive at the SMS
  webhook (YES books, STOP and HELP are handled and recorded in `contact_consent`).
- **Escalation and float pools**: `IEscalationEngine` applies each facility's plan step by step (favourites, float pool, agency, wider radius,
  incentive, alert); a step runs once (unique `shift_escalation_event`). Pool members see a shift before the agency does.
- **Earnings**: instant pay advances a worked, signed-off shift's pay through `IPayoutProvider` for a flat fee; signing off is by the facility, or
  automatic after 48 hours.
- **Recurring jobs** inside the API: the lifecycle sweep every 15 minutes (reminders, the 24-hour eligibility re-check, no-shows, unfilled shifts, automatic
  sign-off, the Timesheets queue), escalation every 5 minutes, outbox delivery, and the business review hourly (sent once per facility and month).
  Run them on one instance only (`RecurringJobs__Enabled=false` elsewhere).
- **Maps** use Leaflet with OpenStreetMap tiles loaded by the visitor's browser; the page's content security policy must allow `tile.openstreetmap.org`.
- **Simulated integrations** (email, SMS and push providers, PDF rendering, payouts and others) sit behind interfaces and are listed with what replaces
  each in `docs/stubs.md`.
- **Ports**: API 6290, website dev server 5734.

Deviations from the Nullref coding standard are listed in `src/AGENTS.md`.
