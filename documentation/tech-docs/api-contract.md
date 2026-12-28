# API contract

`WebsiteApi.Tests/ApiSpecTest` writes `Nullref.ShiftMarketplace.Website/openapi.json` from the running API's swagger document. The website turns it into
`src/lib/api-schema.d.ts` with `npm run api:types`, and `src/lib/api.ts` aliases those types, so the client cannot drift from the server.
`npm run api:types:check` fails when the generated file is stale.

After changing a controller or model: run `dotnet test --filter ApiSpec` (twice, the second run sees the first run's file), commit the new `openapi.json`, run
`npm run api:types`, then `npm run verify`.

Error shape: every error response carries a `traceId`; a 500 has a generic body. Status codes: 401 not signed in or token expired, 423 sign in again,
403 not allowed, 404 not found (also used for rows the caller may not see), 409 conflict (for example, the shift was just booked), 422 a business rule
failed, 400 invalid input.

Route families added in phase 5 (all under `api/v1`): `escalation`, `float-pool`, `outbox` and `message-template` (what was sent), `clinician/consent` and
the inbound `sms` webhook, `earnings` (instant pay), `swap`, `clinician-credential-document` and `credential-review`, `credential-expiry`, `booking/{id}/message`,
`sign-off`, `value`, `business-review`, `compliance`, `audit`, `forecast`, `recommendation` and `phone` (the clinician's phone preview). Every controller has
integration tests for 401 and 403, and its input models have validator tests. Check-in and check-out take an optional position body
(`latitude`, `longitude`, `acceptOutside`).
