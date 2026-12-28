import { ArrivalDetails, OrientationBadge } from '../components/ArrivalDetails'
import { ThreadToggle } from '../components/ShiftThread'
import { useState } from 'react'
import { MAX_PAGE_SIZE } from '../lib/api'
import type { Booking, CancellationReason, Swap } from '../lib/api'
import { Button, ConfirmDialog, EmptyState, ErrorState, Field } from '../components/ui'
import { MyScheduleSkeleton } from '../components/Skeleton'
import { StatusBadge } from '../components/StatusBadge'
import {
  addDays,
  formatDay,
  formatMinutes,
  formatMoney,
  formatTime,
  humanize,
  todayIso,
  zoneAbbreviation,
} from '../lib/format'
import {
  useCancelBooking,
  useCheckIn,
  useCheckOut,
  useMyBookings,
  useOfferSwap,
  useRateBooking,
  useSwaps,
  useWithdrawSwap,
} from '../lib/queries'
import { isLive, offerStatusText, takenStatusText } from '../lib/swap'
import { describeDistance, facilityPoint, outsideBy, readPosition } from '../lib/geo'
import type { Point } from '../lib/geo'

const REASONS: CancellationReason[] = ['ClinicianUnavailable', 'ClinicianIllness', 'Other']
const UPCOMING = ['Confirmed', 'CheckedIn']

/** Minutes from start to end of a shift as written on the facility's wall clock (no zone maths, no `Date` on the shift time). */
function spanMinutes(start: string, end: string): number {
  const at = (s: string) =>
    Date.UTC(
      +s.slice(0, 4),
      +s.slice(5, 7) - 1,
      +s.slice(8, 10),
      +s.slice(11, 13),
      +s.slice(14, 16),
    )
  return Math.max(0, Math.round((at(end) - at(start)) / 60000))
}

/** The signed-in clinician's bookings: check in and out from the phone (time only), cancel, and rate a completed shift. */
export default function MySchedule() {
  const bookings = useMyBookings({ pageSize: MAX_PAGE_SIZE })
  const cancel = useCancelBooking()
  const checkIn = useCheckIn()
  const checkOut = useCheckOut()
  const rate = useRateBooking()
  const swaps = useSwaps()
  const offer = useOfferSwap()
  const withdraw = useWithdrawSwap()
  const [offering, setOffering] = useState<Booking | null>(null)
  const [swapNote, setSwapNote] = useState('')
  const [cancelling, setCancelling] = useState<Booking | null>(null)
  const [rating, setRating] = useState<Booking | null>(null)
  const [reason, setReason] = useState<CancellationReason>('ClinicianUnavailable')
  const [stars, setStars] = useState(5)
  const [locating, setLocating] = useState<string | null>(null)
  const [outside, setOutside] = useState<{
    booking: Booking
    kind: 'in' | 'out'
    point: Point
    meters: number
  } | null>(null)

  const send = (id: string, kind: 'in' | 'out', point: Point | null, acceptOutside: boolean) =>
    (kind === 'in' ? checkIn : checkOut).mutate({ id, ...(point ?? {}), acceptOutside })
  // Asks the browser where the clinician is, once. Declining is fine: the check-in goes through without a place.
  const begin = async (b: Booking, kind: 'in' | 'out') => {
    setLocating(b.bookingId)
    const point = await readPosition()
    setLocating(null)
    const meters = outsideBy(point, facilityPoint(b), b.geofenceRadiusMeters)
    if (point && meters !== null) setOutside({ booking: b, kind, point, meters })
    else send(b.bookingId, kind, point, false)
  }

  if (bookings.isPending) return <MyScheduleSkeleton />
  if (bookings.isError)
    return <ErrorState error={bookings.error} retry={() => void bookings.refetch()} />
  const error =
    cancel.error ?? checkIn.error ?? checkOut.error ?? rate.error ?? offer.error ?? withdraw.error
  const waitingToTake = (swaps.data?.mine ?? []).filter(
    (x) => !x.isMine && x.status === 'PendingApproval',
  )
  const swapOf = (bookingId: string): Swap | undefined =>
    swaps.data?.mine.find((x) => x.bookingId === bookingId && isLive(x))

  const upcoming = bookings.data.items
    .filter((b) => UPCOMING.includes(b.status))
    .sort((a, b) => a.start.localeCompare(b.start))
  const past = bookings.data.items
    .filter((b) => !UPCOMING.includes(b.status))
    .sort((a, b) => b.start.localeCompare(a.start))
  const today = todayIso()
  const weekEnd = addDays(today, 7)
  const thisWeek = upcoming.filter((b) => b.start.slice(0, 10) < weekEnd)
  const next = upcoming[0]
  const scheduledMinutes = upcoming.reduce((sum, b) => sum + spanMinutes(b.start, b.end), 0)

  const group = (list: Booking[]) => {
    const days = [...new Set(list.map((b) => b.start.slice(0, 10)))]
    return days.map((day) => (
      <section key={day} className="day-group" aria-labelledby={`day-${day}`}>
        <h3 id={`day-${day}`} className="day-label">
          {formatDay(day)}
        </h3>
        <div className="card-grid">
          {list
            .filter((b) => b.start.startsWith(day))
            .map((b) => (
              <BookingCard
                key={b.bookingId}
                booking={b}
                busy={checkIn.isPending || checkOut.isPending || locating === b.bookingId}
                onCheckIn={() => void begin(b, 'in')}
                onCheckOut={() => void begin(b, 'out')}
                onRate={() => setRating(b)}
                onCancel={() => setCancelling(b)}
                swap={swapOf(b.bookingId)}
                onOffer={() => setOffering(b)}
                onWithdraw={(id) => withdraw.mutate(id)}
              />
            ))}
        </div>
      </section>
    ))
  }

  return (
    <>
      <div className="page-head">
        <div>
          <h1>My schedule</h1>
          <p>Your bookings: check in and out, rate a finished shift, or cancel.</p>
        </div>
      </div>
      {error && <ErrorState error={error} />}
      <section className="strip" aria-label="Summary">
        <span>
          <strong>{next ? `${formatDay(next.start)}, ${formatTime(next.start)}` : '-'}</strong> next
          shift
        </span>
        <span>
          <strong>{thisWeek.length}</strong> in the next 7 days
        </span>
        <span>
          <strong>{formatMinutes(scheduledMinutes)}</strong> scheduled, start to end
        </span>
      </section>

      {waitingToTake.length > 0 && (
        <section className="panel" aria-labelledby="waiting-title">
          <div className="panel-head">
            <h2 id="waiting-title">Waiting for approval</h2>
          </div>
          <div className="panel-body stack">
            {waitingToTake.map((w) => (
              <p key={w.swapId}>
                <strong>
                  {w.facilityName} · {w.unitName}, {formatDay(w.start)}, {formatTime(w.start)} -{' '}
                  {formatTime(w.end)}
                </strong>
                <br />
                <span className="muted">{takenStatusText(w)}</span>
              </p>
            ))}
          </div>
        </section>
      )}

      <section className="panel" aria-labelledby="upcoming-title">
        <div className="panel-head">
          <div className="row">
            <h2 id="upcoming-title">Upcoming</h2>
            <span className="count">{upcoming.length}</span>
          </div>
        </div>
        {upcoming.length === 0 ? (
          <EmptyState>You have no upcoming shifts.</EmptyState>
        ) : (
          <div className="panel-body">{group(upcoming)}</div>
        )}
      </section>

      <section className="panel" aria-labelledby="past-title">
        <div className="panel-head">
          <div className="row">
            <h2 id="past-title">Past</h2>
            <span className="count">{past.length}</span>
          </div>
        </div>
        {past.length === 0 ? (
          <EmptyState>Finished and cancelled shifts appear here.</EmptyState>
        ) : (
          <div className="panel-body">{group(past)}</div>
        )}
      </section>

      <ConfirmDialog
        open={outside !== null}
        title={`You're not at ${outside?.booking.facilityName ?? 'the facility'}`}
        consequence={
          <p>
            You're {outside ? describeDistance(outside.meters) : ''} from{' '}
            {outside?.booking.facilityName}. Check {outside?.kind === 'out' ? 'out' : 'in'} anyway?
            The facility is told how far away you were.
          </p>
        }
        confirmLabel={outside?.kind === 'out' ? 'Check out anyway' : 'Check in anyway'}
        onCancel={() => setOutside(null)}
        onConfirm={() => {
          if (outside) send(outside.booking.bookingId, outside.kind, outside.point, true)
          setOutside(null)
        }}
      />
      <ConfirmDialog
        open={offering !== null}
        title="Offer this shift to a colleague?"
        consequence={
          <>
            <p>
              Eligible colleagues are told. You stay booked until one of them takes it
              {offering?.facilityName
                ? `, and ${offering.facilityName} may need to approve it`
                : ''}
              . If nobody does, the shift is still yours. Offering a shift is not a cancellation, so
              it does not count against your reliability score.
            </p>
            <Field label="Note for your colleagues (optional)">
              {(id) => (
                <input
                  id={id}
                  value={swapNote}
                  maxLength={500}
                  onChange={(e) => setSwapNote(e.target.value)}
                />
              )}
            </Field>
          </>
        }
        confirmLabel="Offer the shift"
        busy={offer.isPending}
        onCancel={() => setOffering(null)}
        onConfirm={() => {
          if (offering)
            offer.mutate(
              { bookingId: offering.bookingId, note: swapNote },
              {
                onSettled: () => {
                  setOffering(null)
                  setSwapNote('')
                },
              },
            )
        }}
      />
      <ConfirmDialog
        open={cancelling !== null}
        title="Cancel this shift?"
        consequence={
          <>
            <p>
              The shift goes back to other clinicians. If you cancel inside the facility's
              cancellation window, it is recorded against your reliability score.
            </p>
            <Field label="Reason">
              {(id) => (
                <select
                  id={id}
                  value={reason}
                  onChange={(e) => setReason(e.target.value as CancellationReason)}
                >
                  {REASONS.map((r) => (
                    <option key={r} value={r}>
                      {humanize(r)}
                    </option>
                  ))}
                </select>
              )}
            </Field>
          </>
        }
        confirmLabel="Cancel the shift"
        danger
        busy={cancel.isPending}
        onCancel={() => setCancelling(null)}
        onConfirm={() => {
          if (cancelling)
            cancel.mutate(
              { id: cancelling.bookingId, reason },
              { onSettled: () => setCancelling(null) },
            )
        }}
      />
      <ConfirmDialog
        open={rating !== null}
        title={`Rate ${rating?.facilityName ?? 'this facility'}`}
        consequence={
          <Field label="Stars">
            {(id) => (
              <select id={id} value={stars} onChange={(e) => setStars(Number(e.target.value))}>
                {[5, 4, 3, 2, 1].map((n) => (
                  <option key={n} value={n}>
                    {n} {n === 1 ? 'star' : 'stars'}
                  </option>
                ))}
              </select>
            )}
          </Field>
        }
        confirmLabel="Send rating"
        busy={rate.isPending}
        onCancel={() => setRating(null)}
        onConfirm={() => {
          if (rating)
            rate.mutate({ id: rating.bookingId, stars }, { onSettled: () => setRating(null) })
        }}
      />
    </>
  )
}

function BookingCard({
  booking: b,
  busy,
  onCheckIn,
  onCheckOut,
  onRate,
  onCancel,
  swap,
  onOffer,
  onWithdraw,
}: {
  booking: Booking
  busy: boolean
  onCheckIn: () => void
  onCheckOut: () => void
  onRate: () => void
  onCancel: () => void
  swap?: Swap
  onOffer: () => void
  onWithdraw: (swapId: string) => void
}) {
  return (
    <article className="shift-card">
      <div className="shift-card-head">
        <div className="shift-card-link">
          <span className="shift-card-day">
            {b.facilityName} · {b.unitName}
          </span>
          <span className="shift-card-time">
            {formatTime(b.start)} - {formatTime(b.end)} {zoneAbbreviation(b.timeZoneId, b.start)}
          </span>
        </div>
        {b.status === 'Confirmed' && (
          <details className="menu">
            <summary aria-label={`Actions for ${b.facilityName} ${formatDay(b.start)}`}>
              <svg
                width="16"
                height="16"
                viewBox="0 0 24 24"
                fill="currentColor"
                aria-hidden="true"
              >
                <circle cx="5" cy="12" r="1.7" />
                <circle cx="12" cy="12" r="1.7" />
                <circle cx="19" cy="12" r="1.7" />
              </svg>
            </summary>
            <div className="menu-list">
              <button
                type="button"
                onClick={(e) => {
                  e.currentTarget.closest('details')?.removeAttribute('open')
                  if (swap) onWithdraw(swap.swapId)
                  else onOffer()
                }}
              >
                {swap ? 'Take the offer back' : 'Offer this shift'}
              </button>
              <button
                type="button"
                className="menu-danger"
                onClick={(e) => {
                  e.currentTarget.closest('details')?.removeAttribute('open')
                  onCancel()
                }}
              >
                Cancel shift
              </button>
            </div>
          </details>
        )}
      </div>
      <div className="tags">
        <span className="tag">{humanize(b.discipline)}</span>
        <StatusBadge status={b.status} />
        {swap && <StatusBadge status={swap.status} />}
        {b.needsOrientation && <OrientationBadge />}
      </div>
      {swap && <p className="muted small">{offerStatusText(swap)}</p>}
      {(b.status === 'Confirmed' || b.status === 'CheckedIn') && <ArrivalDetails booking={b} />}
      <div className="row row-between">
        <span className="shift-card-pay">{formatMoney(b.payRate)}/hr</span>
        {b.status === 'Confirmed' && (
          <Button variant="primary" busy={busy} data-demo="check-in" onClick={onCheckIn}>
            Check in
          </Button>
        )}
        {b.status === 'CheckedIn' && (
          <Button variant="primary" busy={busy} data-demo="check-out" onClick={onCheckOut}>
            Check out
          </Button>
        )}
        {b.status === 'Completed' && <Button onClick={onRate}>Rate</Button>}
      </div>
      {b.status === 'Completed' && <HoursStatus booking={b} />}
      {(b.status === 'Confirmed' || b.status === 'CheckedIn' || b.status === 'Completed') && (
        <ThreadToggle bookingId={b.bookingId} />
      )}
    </article>
  )
}

/** Where the hours of a worked shift stand: waiting for the facility, confirmed, or confirmed with different times. */
function HoursStatus({ booking: b }: { booking: Booking }) {
  if (!b.isSignedOff)
    return (
      <p className="muted small">Your hours are waiting for {b.facilityName} to confirm them.</p>
    )
  if (b.adjustedStart && b.adjustedEnd)
    return (
      <p className="muted small">
        Hours confirmed as {formatTime(b.adjustedStart)} to {formatTime(b.adjustedEnd)}
        {b.signOffNote ? `: ${b.signOffNote}` : '.'}
      </p>
    )
  return <p className="muted small">Hours confirmed.</p>
}
