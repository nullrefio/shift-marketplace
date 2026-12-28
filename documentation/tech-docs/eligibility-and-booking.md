# Eligibility and booking

A clinician may work a shift only if every requirement holds on the shift's date: discipline, each required certification (current on that date),
minimum years in the unit, availability for that day, no overlapping booking, within the travel radius, and not blocked by the facility.
The pure core is `EligibilityService.Evaluate`; the same rules produce the list shown to clinicians and the plain-words explanation staff see.

Eligibility is evaluated when clinicians are notified, again when one claims or requests, and again 24 hours before the shift.

Escalation changes who is told and how far, never who is allowed: a plan can widen the travel radius (`RadiusBoostPercent` on the shift reaches the
distance rule) and add an incentive up to the facility's cap, and a float pool member is offered a shift first, but every offer still goes only to clinicians
who pass the checks above. Replying YES to a text offer runs the same claim as the app does.

Double-booking is prevented twice: a filtered unique index on `booking.shift_id` for the statuses that hold the shift (confirmed, checked in, completed), and a
clinician-overlap check inside the same transaction as the claim, under an advisory lock. `PostgresConcurrencyTests` fires two simultaneous claims
and expects exactly one booking.

Cancellation windows are per facility. A late clinician cancel or a no-show writes a reliability event; a late facility cancel adds the fee the
facility's agreement sets. The reliability score feeds the ranking of requests.

After the shift: check-in and check-out store the position and its distance from the facility; outside the facility's radius the clinician must confirm.
A worked shift is signed off by the facility (hours may be adjusted by up to 12 hours with a note) or automatically after 48 hours; the signed-off hours
feed the Timesheets hand-off, earnings and analytics.
