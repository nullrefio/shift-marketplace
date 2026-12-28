import type { ReactNode } from 'react'
import type { Shift } from '../lib/api'
import {
  formatDateTime,
  formatDay,
  formatMinutes,
  formatMoney,
  formatTime,
  humanize,
  zoneAbbreviation,
} from '../lib/format'
import { StatusBadge } from './StatusBadge'

/** When a shift is, in the facility's own wall-clock time with its zone beside it (never converted through the browser's zone). */
export function ShiftWhen({ shift }: { shift: Pick<Shift, 'start' | 'end' | 'timeZoneId'> }) {
  return (
    <span>
      {formatDateTime(shift.start)} - {formatTime(shift.end)}{' '}
      {zoneAbbreviation(shift.timeZoneId, shift.start)}
    </span>
  )
}

/** The page heading for one shift: status, role and unit, then when and where. `actions` sit on the right. */
export function ShiftHeading({
  shift: s,
  actions,
  as: Heading = 'h1',
}: {
  shift: Shift
  actions?: ReactNode
  /** Use `h2` when the page already has its own `h1`. */
  as?: 'h1' | 'h2'
}) {
  return (
    <section className="panel detail-head" aria-labelledby="shift-title">
      <div className="stack">
        <div className="title-row">
          <Heading id="shift-title">
            {humanize(s.discipline)} · {s.unitName}
          </Heading>
          <div className="row">
            {s.incentiveAmount > 0 && (
              <span className="badge badge-warning">
                {formatMoney(s.incentiveAmount)} incentive
                {s.incentiveNote ? `: ${s.incentiveNote}` : ''}
              </span>
            )}
            <StatusBadge status={s.status} />
          </div>
        </div>
        <p className="detail-sub">
          <ShiftWhen shift={s} /> · {s.facilityName}
        </p>
      </div>
      {actions && <div className="row">{actions}</div>}
    </section>
  )
}

/** The facts of a shift as a two-column grid of labelled values. */
export function ShiftFacts({ shift: s }: { shift: Shift }) {
  return (
    <section className="panel" aria-labelledby="facts-title">
      <div className="panel-head">
        <h2 id="facts-title">Shift details</h2>
      </div>
      <dl className="facts">
        <div>
          <dt>When</dt>
          <dd>{formatDay(s.start)}</dd>
          <dd className="muted small">
            {formatTime(s.start)} - {formatTime(s.end)} {zoneAbbreviation(s.timeZoneId, s.start)} ·{' '}
            {formatMinutes(s.paidMinutes)} paid
          </dd>
        </div>
        <div>
          <dt>Where</dt>
          <dd>{s.facilityName}</dd>
          <dd className="muted small">
            {s.unitName} ({humanize(s.unitType)})
          </dd>
        </div>
        <div>
          <dt>Role</dt>
          <dd>{humanize(s.discipline)}</dd>
          {s.minimumUnitExperienceYears > 0 && (
            <dd className="muted small">
              {s.minimumUnitExperienceYears}+{' '}
              {s.minimumUnitExperienceYears === 1 ? 'year' : 'years'} in the unit
            </dd>
          )}
        </div>
        <div>
          <dt>Required credentials</dt>
          <dd>
            {s.requiredCertifications.length === 0 ? (
              <span className="muted">None beyond the licence</span>
            ) : (
              <span className="tags">
                {s.requiredCertifications.map((c) => (
                  <span key={c} className="tag">
                    {c.toUpperCase()}
                  </span>
                ))}
              </span>
            )}
          </dd>
        </div>
        <div>
          <dt>How it is taken</dt>
          <dd>{s.claimMode === 'InstantBook' ? 'Instant book' : 'By request'}</dd>
        </div>
        {s.notes && (
          <div>
            <dt>Notes</dt>
            <dd>{s.notes}</dd>
          </div>
        )}
      </dl>
    </section>
  )
}

/**
 * Hourly rates and what they come to over the paid hours. Each rate shows only when the API sends it (facility users
 * never see the pay rate). The incentive is its own line and is not folded into the spread (D8).
 */
export function ShiftRates({ shift: s }: { shift: Shift }) {
  const hours = s.paidMinutes / 60
  const bill = s.billRate ?? null
  const pay = s.payRate ?? null
  if (bill == null && pay == null && s.incentiveAmount <= 0) return null
  const spread = bill != null && pay != null ? bill - pay : null
  const payShare = bill != null && pay != null && bill > 0 ? (100 * pay) / bill : null
  return (
    <section className="panel" aria-labelledby="rates-title">
      <div className="panel-head">
        <h2 id="rates-title">Rates</h2>
        <span className="muted small">per hour · {formatMinutes(s.paidMinutes)} paid</span>
      </div>
      <table className="rates">
        <thead className="sr-only">
          <tr>
            <th scope="col">Line</th>
            <th scope="col">Per hour</th>
            <th scope="col">Shift total</th>
          </tr>
        </thead>
        <tbody>
          {bill != null && (
            <tr>
              <th scope="row">Bill rate</th>
              <td className="num">{formatMoney(bill)}</td>
              <td className="num muted">{formatMoney(bill * hours)}</td>
            </tr>
          )}
          {pay != null && (
            <tr>
              <th scope="row">Pay rate</th>
              <td className="num">{formatMoney(pay)}</td>
              <td className="num muted">{formatMoney(pay * hours)}</td>
            </tr>
          )}
          {spread != null && (
            <tr className="rates-total">
              <th scope="row">Spread</th>
              <td className="num">{formatMoney(spread)}</td>
              <td className="num">{formatMoney(spread * hours)}</td>
            </tr>
          )}
          {s.incentiveAmount > 0 && (
            <tr>
              <th scope="row">
                Incentive
                {s.incentiveNote && <span className="rates-note">{s.incentiveNote}</span>}
              </th>
              <td className="num tone-success" colSpan={2}>
                {formatMoney(s.incentiveAmount)}
              </td>
            </tr>
          )}
        </tbody>
      </table>
      {payShare != null && (
        <div className="rates-split">
          <div
            className="mixbar"
            role="img"
            aria-label={`Pay is ${Math.round(payShare)}% of the bill rate`}
          >
            <div className="mix-open" style={{ width: `${payShare}%` }} />
            <div className="mix-completed" style={{ width: `${100 - payShare}%` }} />
          </div>
          <ul className="legend">
            <li>
              <span className="swatch mix-open" aria-hidden="true" />
              Pay {Math.round(payShare)}%
            </li>
            <li>
              <span className="swatch mix-completed" aria-hidden="true" />
              Spread {Math.round(100 - payShare)}%
            </li>
          </ul>
        </div>
      )}
    </section>
  )
}
