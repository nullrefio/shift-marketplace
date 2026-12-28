import { hasArrivalDetails, telHref } from '../lib/shiftDay'
import type { Booking } from '../lib/api'

/** Where to go, where to park and who to ask for, and the facility's orientation note on a first shift there. */
export function ArrivalDetails({ booking: b }: { booking: Booking }) {
  if (!hasArrivalDetails(b)) return null
  const tel = telHref(b.reportToPhone)
  return (
    <dl className="arrival" aria-label="Arrival details">
      {b.arrivalInstructions && (
        <>
          <dt>Arrival</dt>
          <dd>{b.arrivalInstructions}</dd>
        </>
      )}
      {b.parkingNotes && (
        <>
          <dt>Parking</dt>
          <dd>{b.parkingNotes}</dd>
        </>
      )}
      {(b.reportToName || b.reportToPhone) && (
        <>
          <dt>Ask for</dt>
          <dd>
            {b.reportToName}
            {b.reportToName && b.reportToPhone ? ', ' : ''}
            {tel ? <a href={tel}>{b.reportToPhone}</a> : b.reportToPhone}
          </dd>
        </>
      )}
      {b.needsOrientation && b.orientationNote && (
        <>
          <dt>First time here</dt>
          <dd>{b.orientationNote}</dd>
        </>
      )}
    </dl>
  )
}

export function OrientationBadge() {
  return (
    <span className="badge badge-info" title="First shift at this facility">
      <span aria-hidden="true">◔</span> Orientation
    </span>
  )
}
