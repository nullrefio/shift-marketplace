# AGENTS.md

## What this is

`INotificationService` with log-only, email, text, push and in-app senders behind the `Notifications:*` kill switches (decision D10; transports, outbox and templates in PLAN-phase-5.md step 28).

## Conventions

- A sender renders the message (`MessageComposer`: an admin's `message_template` row, else `Templates/BuiltInTemplates`; `{{field}}` placeholders, HTML-encoded in HTML) and hands it to a transport (`IEmailTransport`, `ISmsTransport`, `IPushTransport`). The `Simulated*` transports write `notification_outbox` as `Queued` with a generated provider id; `OutboxDeliveryJob` (in Services.Core) moves them to `Sent` and `Delivered`. `Transports:Email|Sms|Push` picks the implementation; anything but `Simulated` reports "not configured" in the log.
- Text messages go only to a clinician with a phone and `SmsOptedIn`, are fitted to 160 characters with the short link kept (`TemplateRenderer.FitSms`), and are held in the recipient's quiet hours (21:00 to 08:00 local, `NotificationSettings`) with `not_before_timestamp` set.
- Adding a merge field: add it to `Templates/MergeFields.cs` and fill it where the request is built (`NotificationTemplates.Fields` for shifts). Adding a kind: a `NotificationKindConstants` value; it gets the generic templates until you add wording in `BuiltInTemplates`.

## Known gaps / verification status

- Built and tested on 2026-10-27 (.NET 10 SDK, PostgreSQL 16): `dotnet build` and `dotnet test` on the whole solution pass. Counts and the open gaps are in `../AGENTS.md`.
- `NotificationService` de-duplicates senders by channel: the DI scan registers each sender twice, which wrote duplicate `notification_log` rows. Email, text and push run on **simulated transports** (stubs `EMAIL-TRANSPORT`, `SMS-TRANSPORT`, `PUSH-TRANSPORT`, `docs/stubs.md`): nothing leaves the building. Live ones need SMTP/SES credentials and a bounce webhook; an SMS provider account, 10DLC sender registration and a delivery-receipt webhook; FCM and APNs keys.

## Texts and conversations (step 29)

An offer text ends with `{{reply}}` ("Reply YES to book" for instant-book, "Reply YES to request" for request mode); `TemplateRenderer.FitSms` keeps the link and what follows it when it has to cut. `NotificationKindConstants.SmsReply` is the direct answer to a text the clinician sent: it has no template (the wording is in `SmsInboundService`) and `MergeFields.Kinds` leaves it out. `SmsNotificationSender` sets quiet hours aside for ten minutes after a clinician's own text (`SmsInbound`), so the confirmation of a booking made by replying YES is not held overnight.

`FloatPoolAdded` (step 32) is an email to the clinician added to a pool and has no shift merge fields. `EscalationAlert` (step 31) goes to the agency team by email and has no shift merge fields (like `BusinessReviewReady`); staff have no phone number, so it is never a text.
