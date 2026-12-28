import { useState } from 'react'
import { Button, ConfirmDialog, EmptyState, ErrorState } from './ui'
import { formatDay, formatMoney, formatTime, humanize, zoneAbbreviation } from '../lib/format'
import { takeConsequence } from '../lib/swap'
import type { Swap } from '../lib/api'
import { useSwaps, useTakeSwap } from '../lib/queries'

/** Shifts colleagues are giving away that this clinician could take. Shown above "Shifts for me", and nothing at all when there are none. */
export function SwapOffers() {
  const swaps = useSwaps()
  const take = useTakeSwap()
  const [taking, setTaking] = useState<Swap | null>(null)

  if (swaps.isError) return <ErrorState error={swaps.error} retry={() => void swaps.refetch()} />
  const offers = swaps.data?.available ?? []
  if (offers.length === 0) return null

  return (
    <section className="panel" aria-labelledby="swap-offers">
      <div className="panel-head">
        <div>
          <h2 id="swap-offers">Offered by colleagues</h2>
          <p>Booked clinicians who cannot work these shifts. Take one and it is yours.</p>
        </div>
        <span className="count">{offers.length}</span>
      </div>
      <div className="panel-body">
        <div className="card-grid">
          {offers.map((o) => (
            <article key={o.swapId} className="shift-card">
              <div className="shift-card-head">
                <div className="shift-card-link">
                  <span className="shift-card-day">{formatDay(o.start)}</span>
                  <span className="shift-card-time">
                    {formatTime(o.start)} - {formatTime(o.end)}{' '}
                    {zoneAbbreviation(o.timeZoneId, o.start)}
                  </span>
                </div>
              </div>
              <div>
                <strong>{o.facilityName}</strong>
                <div className="muted small">{o.unitName}</div>
              </div>
              <div className="tags">
                <span className="tag tag-info">Swap from {o.offeredBy}</span>
                {o.isFavoriteFacility && <span className="tag tag-warning">★ Your favourite</span>}
                <span className="tag">{humanize(o.discipline)}</span>
                {o.incentiveAmount > 0 && (
                  <span className="tag tag-success">
                    +{formatMoney(o.incentiveAmount)} incentive
                  </span>
                )}
              </div>
              {o.note && <p className="muted small">“{o.note}”</p>}
              <div className="row row-between">
                <span className="shift-card-pay">{formatMoney(o.payRate)}/hr</span>
                <Button variant="primary" onClick={() => setTaking(o)}>
                  Take this shift
                </Button>
              </div>
            </article>
          ))}
        </div>
        {take.isError && <ErrorState error={take.error} />}
      </div>
      <ConfirmDialog
        open={taking !== null}
        title="Take this shift?"
        confirmLabel="Take the shift"
        busy={take.isPending}
        onCancel={() => setTaking(null)}
        onConfirm={() => {
          if (taking) take.mutate(taking.swapId, { onSettled: () => setTaking(null) })
        }}
        consequence={
          taking && (
            <>
              <p>
                {taking.facilityName}, {taking.unitName}: {formatDay(taking.start)},{' '}
                {formatTime(taking.start)} - {formatTime(taking.end)}.
              </p>
              <p>{takeConsequence(taking.needsApproval)}</p>
            </>
          )
        }
      />
    </section>
  )
}

/** Swaps waiting for a facility user to approve. Nothing is rendered when none are waiting. */
export function SwapApprovals({
  swaps,
  onApprove,
  onDecline,
  busy,
}: {
  swaps: Swap[]
  onApprove: (id: string) => void
  onDecline: (id: string) => void
  busy: boolean
}) {
  if (swaps.length === 0) return <EmptyState>No swaps are waiting for you.</EmptyState>
  return (
    <div className="table-wrap">
      <table className="data-table">
        <thead>
          <tr>
            <th scope="col">Shift</th>
            <th scope="col">Giving it up</th>
            <th scope="col">Taking over</th>
            <th scope="col">
              <span className="sr-only">Actions</span>
            </th>
          </tr>
        </thead>
        <tbody>
          {swaps.map((s) => (
            <tr key={s.swapId}>
              <th scope="row">
                {formatDay(s.start)}, {formatTime(s.start)} - {formatTime(s.end)}
                <div className="muted">
                  {s.facilityName} · {s.unitName} · {humanize(s.discipline)}
                </div>
              </th>
              <td>
                {s.offeredBy}
                {s.note && <div className="muted">“{s.note}”</div>}
              </td>
              <td>{s.takenBy}</td>
              <td className="row row-end">
                <Button disabled={busy} onClick={() => onDecline(s.swapId)}>
                  Decline
                </Button>
                <Button variant="primary" disabled={busy} onClick={() => onApprove(s.swapId)}>
                  Approve
                </Button>
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
