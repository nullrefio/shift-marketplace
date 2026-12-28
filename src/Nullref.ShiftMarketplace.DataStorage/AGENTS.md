# AGENTS.md

## What this is

Entities, configurations, `DataContext` (single-tenant `ContextBase`, snake_case, ICU collation) and `SCHEMA.md`.

## Conventions

- Entities and most configurations were generated from one spec (see `SCHEMA.md`); edit the C# files directly from now on.
- **Unique indexes are fluent *and* `[Indexed]`**: `IndexedAttribute(isUnique: true)` builds a non-unique index in `Nullref.EFCore.Extensions` 2026.922.700.
- `booking.shift_id` has a filtered unique index (`status IN (1, 2, 3)`): one active booking per shift (decision D6). It is the database half of the double-booking guard; the service adds the clinician-overlap check.
- Money columns are `numeric(12,2)` via `[Column(TypeName = DatabaseConstantValues.MoneyColumnType)]`, re-applied after the base `OnModelCreating` as in Timesheets.
- `shift.filled_timestamp`, `shift.eligible_count_at_post` and the `shift_view` table (migration `AnalyticsFacts`) hold the facts analytics needs and cannot derive (step 23).
- `audit_event` (migration `AuditAndEligibilitySnapshot`, step 27) is append-only: `DataContext` throws on an update or delete and a Postgres trigger refuses them. It has no foreign keys so it outlives accounts. `booking.eligibility_snapshot_json` holds the credentials valid on the shift date at booking.
- `contact_consent` (every text opt-in and opt-out, with the wording version) and `sms_inbound` (every text a clinician sent us and what we did) are step 29 (migration `SmsConsentAndInbound`); `clinician.sms_opted_in` stays the current state.
- `float_pool_member`, `booking.worker_source` and the two `facility.float_pool_*` columns are step 32 (migration `FloatPool`; existing rows default to fee 3, wait 30 and Agency).
- `pay_advance` and `pay_advance_booking` (instant pay), `booking.signed_off_timestamp` and `clinician.payout_destination` are step 35 (migration `PayAdvance`; existing clinicians default to a card ending 4242, existing bookings to not signed off). `pay_advance_booking.booking_id` is unique: one advance per shift.
- `shift_swap`, `clinician_favorite_facility`, `facility.swap_needs_approval` and booking status `SwappedOut` (7) are step 36 (migration `SwapAndFavoriteFacility`). `SwappedOut` is outside the active statuses (1, 2, 3), so the unique index on `booking.shift_id` lets the taker's booking in once the original has stepped aside; `shift_swap.booking_id` has its own filtered unique index (status 1 and 2).
- `credential_document`, `stored_document`, `clinician_credential_snapshot.last_reminder_days` and `clinician.onboarded_timestamp` are step 37 (migration `CredentialDocuments`, which marks every existing clinician onboarded). `stored_document` holds the file bytes (stub DOC-STORAGE); `credential_document` is the review record.
- `facility_escalation_policy`, `facility_escalation_step` and `shift_escalation_event` are step 31 (migration `Escalation`); `shift.radius_boost_percent` is how escalation widens one shift's travel radius. The unique indexes on (facility, action) and (shift, action) are declared fluently, as for the other unique indexes.
- `notification_outbox`, `message_template` and `short_link` (migration `NotificationOutbox`, step 28) hold the rendered messages, admins' wording and text-message links; `notification_log.outbox_message_id` and `clinician.sms_opted_in` are new.
- `facility_cost_baseline` and `facility_budget` (migration `ValueBaselinesBudgets`, step 26) hold the facility's own savings baseline and monthly budgets; see `SCHEMA.md`.
- `clinician_credential_snapshot` is the Credential Vault stand-in and is dropped in step 18.

## Known gaps / verification status

- Built and tested on 2026-10-25 (.NET 10 SDK, PostgreSQL 18): `dotnet build` and `dotnet test` on the whole solution pass. Counts and the open gaps are in `../AGENTS.md`.
- Nullable enum properties (`Booking.CancellationReason`, `Shift.CancellationReason`, `ClinicianAvailability.DayOfWeek`, `ClinicianCredentialSnapshot.Certification`/`Discipline`) have **no** `[EnumConstraint]`: the attribute rejects null, which broke 30 tests. A comment on each says so; it is a deviation listed in `../AGENTS.md`.
- Step 38 (migration `ArrivalDetailsAndShiftMessages`): `shift_message`, four arrival columns on `facility_unit` and `facility.orientation_note`. Orientation is derived from completed bookings; there is no orientation table.
- Step 39 (migration `GeofenceAndSignOff`): booking location and sign-off columns, `facility.geofence_radius_meters` (existing rows get 400). Earlier completed bookings have no sign-off; the 48 hour sweep signs them off on its first run, with audit events.
