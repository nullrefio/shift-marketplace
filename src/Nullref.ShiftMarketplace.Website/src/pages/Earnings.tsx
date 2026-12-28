import { useState } from 'react'
import { Button, ConfirmDialog, EmptyState, ErrorState } from '../components/ui'
import { KpiSkeleton } from '../components/Skeleton'
import { StatusBadge } from '../components/StatusBadge'
import { advanceable, advanceProblem, quote, stageNote } from '../lib/earnings'
import { formatDate, formatLocalDate, formatMoney, humanize } from '../lib/format'
import { useEarnings, useMyClinician, useRequestPayAdvance } from '../lib/queries'

const PERIOD_LABELS: Record<string, string> = {
  Week: 'This week',
  Month: 'This month',
  YearToDate: 'Year to date',
}

/** What the signed-in clinician has earned, shift by shift, and the option to take part of it early. */
export default function Earnings() {
  const me = useMyClinician()
  const clinicianId = me.data?.clinicianId
  const earnings = useEarnings(clinicianId)
  const request = useRequestPayAdvance()
  const [open, setOpen] = useState(false)
  const [skipped, setSkipped] = useState<ReadonlySet<string>>(new Set())

  if (me.isError) return <ErrorState error={me.error} retry={() => void me.refetch()} />
  if (earnings.isError)
    return <ErrorState error={earnings.error} retry={() => void earnings.refetch()} />
  if (me.isPending || earnings.isPending) return <KpiSkeleton count={4} />

  const data = earnings.data
  const ready = advanceable(data.lines)
  const chosen = new Set(ready.filter((l) => !skipped.has(l.bookingId)).map((l) => l.bookingId))
  const q = quote(data.lines, chosen, data.instantPay.fee)
  const problem = advanceProblem(q, data.instantPay.minimumAdvance)
  const destination = data.instantPay.destination

  const toggle = (id: string) => {
    const next = new Set(skipped)
    if (next.has(id)) next.delete(id)
    else next.add(id)
    setSkipped(next)
  }

  const send = () => {
    if (!clinicianId) return
    request.mutate(
      { clinicianId, bookingIds: [...chosen] },
      {
        onSuccess: () => {
          setOpen(false)
          setSkipped(new Set())
        },
      },
    )
  }

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Earnings</h1>
          <p>What you have earned, shift by shift, and what you can take before payday.</p>
        </div>
      </div>

      <section className="kpis" aria-label="Earnings so far">
        {data.periods.map((p) => (
          <div className="kpi" key={p.period}>
            <div className="kpi-label">{PERIOD_LABELS[p.period] ?? humanize(p.period)}</div>
            <div className="kpi-value">{formatMoney(p.pay)}</div>
            <div className="kpi-note">
              {p.shifts} {p.shifts === 1 ? 'shift' : 'shifts'} · {p.hours} hours
            </div>
          </div>
        ))}
        <div className="kpi">
          <div className="kpi-label">Coming up</div>
          <div className="kpi-value">{formatMoney(data.upcomingPay)}</div>
          <div className="kpi-note">
            {data.upcomingShifts} booked {data.upcomingShifts === 1 ? 'shift' : 'shifts'}
          </div>
        </div>
      </section>

      <section className="panel" aria-labelledby="instant-pay">
        <div className="panel-head">
          <div>
            <h2 id="instant-pay">Instant pay</h2>
            <p>
              Take up to {data.instantPay.limitPercent}% of a signed-off shift now. A flat{' '}
              {formatMoney(data.instantPay.fee)} fee comes out of the payout, and the rest arrives
              with your next paycheck.
            </p>
          </div>
        </div>
        <div className="panel-body row">
          {data.instantPay.eligibleShifts === 0 ? (
            <EmptyState>
              Nothing is ready yet. A shift can be paid early once the facility has signed it off.
            </EmptyState>
          ) : (
            <>
              <div className="stack">
                <strong>{formatMoney(data.instantPay.maxAdvance)} available</strong>
                <span className="muted">
                  From {data.instantPay.eligibleShifts}{' '}
                  {data.instantPay.eligibleShifts === 1 ? 'shift' : 'shifts'} worth{' '}
                  {formatMoney(data.instantPay.eligiblePay)}
                </span>
              </div>
              <Button variant="primary" data-demo="get-paid-now" onClick={() => setOpen(true)}>
                Get paid now
              </Button>
            </>
          )}
        </div>
        {request.isError && (
          <div className="panel-body">
            <ErrorState error={request.error} />
          </div>
        )}
      </section>

      <section className="panel" aria-labelledby="pay-lines">
        <div className="panel-head">
          <h2 id="pay-lines">Your shifts</h2>
          <span className="muted">As of {formatDate(data.asOf)}</span>
        </div>
        {data.lines.length === 0 ? (
          <div className="panel-body">
            <EmptyState>Shifts you book will show up here with what they pay.</EmptyState>
          </div>
        ) : (
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col">Shift</th>
                  <th scope="col">Hours</th>
                  <th scope="col">Rate</th>
                  <th scope="col">Incentive</th>
                  <th scope="col">Pay</th>
                  <th scope="col">Status</th>
                </tr>
              </thead>
              <tbody>
                {data.lines.map((l) => (
                  <tr key={l.bookingId}>
                    <th scope="row">
                      {formatDate(l.start.slice(0, 10))}
                      <div className="muted">
                        {l.facilityName} · {l.unitName}
                      </div>
                    </th>
                    <td>{l.hours}</td>
                    <td>{formatMoney(l.payRate)}</td>
                    <td>{l.incentive > 0 ? formatMoney(l.incentive) : '-'}</td>
                    <td>{formatMoney(l.pay)}</td>
                    <td>
                      <StatusBadge status={l.status} />
                      <div className="muted">
                        {l.advancedAmount > 0
                          ? `${formatMoney(l.advancedAmount)} paid early`
                          : stageNote(l.status)}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {data.advances.length > 0 && (
        <section className="panel" aria-labelledby="advances">
          <div className="panel-head">
            <h2 id="advances">Instant pay history</h2>
          </div>
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col">Requested</th>
                  <th scope="col">Amount</th>
                  <th scope="col">Fee</th>
                  <th scope="col">You received</th>
                  <th scope="col">To</th>
                  <th scope="col">Status</th>
                </tr>
              </thead>
              <tbody>
                {data.advances.map((a) => (
                  <tr key={a.payAdvanceId}>
                    <th scope="row">{formatLocalDate(a.requestedUtc)}</th>
                    <td>{formatMoney(a.amount)}</td>
                    <td>{formatMoney(a.fee)}</td>
                    <td>{formatMoney(a.netAmount)}</td>
                    <td>{a.destination}</td>
                    <td>
                      <StatusBadge status={a.status} />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}

      <ConfirmDialog
        open={open}
        title="Get paid now"
        confirmLabel={`Send ${formatMoney(q.net)}`}
        busy={request.isPending}
        onConfirm={send}
        onCancel={() => setOpen(false)}
        consequence={
          <>
            <fieldset className="stack">
              <legend>Shifts to include</legend>
              {ready.map((l) => (
                <label key={l.bookingId} className="check">
                  <input
                    type="checkbox"
                    checked={chosen.has(l.bookingId)}
                    onChange={() => toggle(l.bookingId)}
                  />{' '}
                  {formatDate(l.start.slice(0, 10))} · {l.facilityName} ·{' '}
                  {formatMoney(l.advanceLimit)}
                </label>
              ))}
            </fieldset>
            <dl className="summary">
              <dt>Amount</dt>
              <dd>{formatMoney(q.amount)}</dd>
              <dt>Fee</dt>
              <dd>{formatMoney(q.fee)}</dd>
              <dt>You receive</dt>
              <dd>
                <strong>{formatMoney(q.net)}</strong>
              </dd>
              <dt>Sent to</dt>
              <dd>{destination}</dd>
            </dl>
            {problem && <p role="alert">{problem}</p>}
          </>
        }
      />
    </>
  )
}
