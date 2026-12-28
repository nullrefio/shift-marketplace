import { useState } from 'react'
import { Button, ErrorState, Field } from '../components/ui'
import { AvailabilitySkeleton } from '../components/Skeleton'
import { formatDateTime, humanize, toApiLocal } from '../lib/format'
import {
  useAddAvailability,
  useAvailability,
  useMyClinician,
  useRemoveAvailability,
} from '../lib/queries'

const DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday']

function minutes(time: string): number {
  const [h, m] = time.split(':').map(Number)
  return h * 60 + m
}

function clock(total: number): string {
  const h = Math.floor(total / 60)
  const m = total % 60
  return `${String(h).padStart(2, '0')}:${String(m).padStart(2, '0')}`
}

/** Weekly windows (no window means available at any time) and one-off blackouts, in the clinician's own time zone. */
export default function Availability() {
  const me = useMyClinician()
  const list = useAvailability(me.data?.clinicianId)
  const add = useAddAvailability()
  const remove = useRemoveAvailability()
  const [day, setDay] = useState('Monday')
  const [from, setFrom] = useState('07:00')
  const [to, setTo] = useState('19:00')
  const [blackoutStart, setBlackoutStart] = useState('')
  const [blackoutEnd, setBlackoutEnd] = useState('')

  if (me.isPending || list.isPending) return <AvailabilitySkeleton />
  if (me.isError) return <ErrorState error={me.error} />
  if (list.isError) return <ErrorState error={list.error} />
  const clinicianId = me.data.clinicianId
  const error = add.error ?? remove.error

  const weekly = list.data.filter((a) => a.kind === 'Weekly')
  const blackouts = list.data.filter((a) => a.kind !== 'Weekly')
  const windowsFor = (d: string) =>
    weekly
      .filter((a) => a.dayOfWeek === d)
      .sort((a, b) => (a.startMinuteOfDay ?? 0) - (b.startMinuteOfDay ?? 0))

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Availability</h1>
          <p>
            Weekly windows and time off, in your own time zone.{' '}
            {weekly.length === 0 && 'With no windows set you are shown shifts at any time.'}
          </p>
        </div>
      </div>
      {error && <ErrorState error={error} />}

      <section className="panel" aria-labelledby="week-title">
        <div className="panel-head">
          <h2 id="week-title">Weekly windows</h2>
        </div>
        <ul className="week-grid">
          {DAYS.map((d) => (
            <li key={d}>
              <span className="week-day">{d}</span>
              <span className="tags">
                {windowsFor(d).map((a) => {
                  const label = `${clock(a.startMinuteOfDay ?? 0)}-${clock(a.endMinuteOfDay ?? 0)}`
                  return (
                    <span key={a.availabilityId} className="tag tag-window">
                      {label}
                      <button
                        type="button"
                        className="tag-remove"
                        aria-label={`Remove ${d} ${label}`}
                        disabled={remove.isPending}
                        onClick={() => remove.mutate({ clinicianId, id: a.availabilityId })}
                      >
                        ×
                      </button>
                    </span>
                  )
                })}
                {windowsFor(d).length === 0 && (
                  <span className="muted">
                    {weekly.length === 0 ? 'Any time' : 'Not available'}
                  </span>
                )}
              </span>
            </li>
          ))}
        </ul>
      </section>

      <section className="panel" aria-labelledby="off-title">
        <div className="panel-head">
          <div className="row">
            <h2 id="off-title">Time off</h2>
            <span className="count">{blackouts.length}</span>
          </div>
        </div>
        {blackouts.length === 0 ? (
          <div className="empty-inline">
            <div>
              <strong>No time off set</strong>
              <p>Add a period below when you cannot work.</p>
            </div>
          </div>
        ) : (
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col">From</th>
                  <th scope="col">Until</th>
                  <th scope="col">
                    <span className="sr-only">Actions</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {blackouts.map((a) => (
                  <tr key={a.availabilityId}>
                    <td className="nowrap">{formatDateTime(a.blackoutStart ?? '')}</td>
                    <td className="nowrap">{formatDateTime(a.blackoutEnd ?? '')}</td>
                    <td className="num">
                      <Button
                        className="btn-sm"
                        aria-label={`Remove time off from ${formatDateTime(a.blackoutStart ?? '')}`}
                        onClick={() => remove.mutate({ clinicianId, id: a.availabilityId })}
                      >
                        Remove
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      <div className="detail-grid">
        <section className="panel detail-aside" aria-labelledby="add-window-title">
          <div className="panel-head">
            <h2 id="add-window-title">Add a weekly window</h2>
          </div>
          <div className="panel-body">
            <div className="form-grid">
              <Field label="Day">
                {(id) => (
                  <select id={id} value={day} onChange={(e) => setDay(e.target.value)}>
                    {DAYS.map((d) => (
                      <option key={d} value={d}>
                        {humanize(d)}
                      </option>
                    ))}
                  </select>
                )}
              </Field>
              <Field label="From">
                {(id) => (
                  <input
                    id={id}
                    type="time"
                    value={from}
                    onChange={(e) => setFrom(e.target.value)}
                  />
                )}
              </Field>
              <Field label="To">
                {(id) => (
                  <input id={id} type="time" value={to} onChange={(e) => setTo(e.target.value)} />
                )}
              </Field>
            </div>
          </div>
          <div className="form-actions">
            <Button
              variant="primary"
              busy={add.isPending}
              onClick={() =>
                add.mutate({
                  clinicianId,
                  body: {
                    kind: 'Weekly',
                    dayOfWeek: day,
                    startMinuteOfDay: minutes(from),
                    endMinuteOfDay: minutes(to),
                  },
                })
              }
            >
              Add window
            </Button>
          </div>
        </section>

        <section className="panel detail-aside" aria-labelledby="add-off-title">
          <div className="panel-head">
            <h2 id="add-off-title">Add a time off</h2>
          </div>
          <div className="panel-body">
            <div className="form-grid">
              <Field label="From">
                {(id) => (
                  <input
                    id={id}
                    type="datetime-local"
                    value={blackoutStart}
                    onChange={(e) => setBlackoutStart(e.target.value)}
                  />
                )}
              </Field>
              <Field label="Until">
                {(id) => (
                  <input
                    id={id}
                    type="datetime-local"
                    value={blackoutEnd}
                    onChange={(e) => setBlackoutEnd(e.target.value)}
                  />
                )}
              </Field>
            </div>
          </div>
          <div className="form-actions">
            <Button
              variant="primary"
              disabled={!blackoutStart || !blackoutEnd}
              busy={add.isPending}
              onClick={() =>
                add.mutate({
                  clinicianId,
                  body: {
                    kind: 'Blackout',
                    blackoutStart: toApiLocal(blackoutStart),
                    blackoutEnd: toApiLocal(blackoutEnd),
                  },
                })
              }
            >
              Add time off
            </Button>
          </div>
        </section>
      </div>
    </>
  )
}
