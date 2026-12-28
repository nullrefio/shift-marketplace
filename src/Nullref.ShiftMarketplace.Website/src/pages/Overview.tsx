import { useState } from 'react'
import { Link } from 'react-router-dom'
import { EmptyState, ErrorState, PagedRows, Pager } from '../components/ui'
import { KpiSkeleton, PanelTableSkeleton } from '../components/Skeleton'
import type { ColumnBone } from '../components/Skeleton'
import { Meter } from '../components/Meter'
import {
  DISCIPLINES,
  addDays,
  formatDate,
  formatDay,
  formatTime,
  humanize,
  todayIso,
  zoneAbbreviation,
} from '../lib/format'
import { useFillRates, useShifts } from '../lib/queries'
import type { Discipline, FillRate, Shift, ShiftPage } from '../lib/api'

const PAGE_SIZE = 15
const UNFILLED_COLUMNS: ColumnBone[] = [
  { w: '70%' },
  { w: '60%' },
  { w: '50%' },
  { w: '60%' },
  { button: true, num: true },
]

/** Agency view: each facility's fill rate over the last four weeks and next two, and the shifts nobody filled. */
export default function Overview() {
  const from = addDays(todayIso(), -28)
  const to = addDays(todayIso(), 14)
  const rates = useFillRates(from, to)
  const [role, setRole] = useState<Discipline | null>(null)
  const [pageNumber, setPageNumber] = useState(1)
  const unfilled = useShifts({
    status: 'Unfilled',
    from,
    to,
    discipline: role ?? undefined,
    pageNumber,
    pageSize: PAGE_SIZE,
  })

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Operations</h1>
          <p>
            Fill performance from {formatDate(from)} to {formatDate(to)}
          </p>
        </div>
        <Link to="/post" className="btn btn-primary">
          Post shifts
        </Link>
      </div>
      {rates.isPending && <KpiSkeleton />}
      {rates.isSuccess && rates.data.length > 0 && <Totals rates={rates.data} />}
      <section className="panel" aria-labelledby="fill-rate-title">
        <div className="panel-head">
          <div>
            <h2 id="fill-rate-title">Fill rate by facility</h2>
            <p>Lowest first, so the facilities that need help are at the top</p>
          </div>
          <ul className="legend" aria-label="Shift mix key">
            <li>
              <span className="swatch mix-completed" aria-hidden="true" />
              Completed
            </li>
            <li>
              <span className="swatch mix-booked" aria-hidden="true" />
              Booked
            </li>
            <li>
              <span className="swatch mix-open" aria-hidden="true" />
              Open
            </li>
            <li>
              <span className="swatch mix-unfilled" aria-hidden="true" />
              Unfilled
            </li>
          </ul>
        </div>
        {rates.isPending ? (
          <PanelTableSkeleton
            label="Loading fill rates"
            cols={[
              { w: '60%' },
              { w: '100%' },
              { num: true },
              { num: true },
              { num: true },
              { num: true },
              { num: true },
              { bar: true },
            ]}
          />
        ) : rates.isError ? (
          <ErrorState error={rates.error} retry={() => void rates.refetch()} />
        ) : rates.data.length === 0 ? (
          <EmptyState>No shifts in this period.</EmptyState>
        ) : (
          <FillRateTable rates={rates.data} />
        )}
      </section>
      <section className="panel" aria-labelledby="unfilled-title">
        {unfilled.isPending ? (
          <>
            <div className="panel-head">
              <h2 id="unfilled-title">Unfilled shifts</h2>
            </div>
            <PanelTableSkeleton label="Loading unfilled shifts" cols={UNFILLED_COLUMNS} />
          </>
        ) : unfilled.isError ? (
          <ErrorState error={unfilled.error} retry={() => void unfilled.refetch()} />
        ) : (
          <UnfilledShifts
            page={unfilled.data}
            loading={unfilled.isPlaceholderData}
            role={role}
            onRole={(next) => {
              setRole(next)
              setPageNumber(1)
            }}
            onPage={setPageNumber}
          />
        )}
      </section>
    </>
  )
}

function Totals({ rates }: { rates: FillRate[] }) {
  const sum = (pick: (r: FillRate) => number) => rates.reduce((n, r) => n + pick(r), 0)
  const posted = sum((r) => r.posted)
  const filled = sum((r) => r.filled)
  const unfilled = sum((r) => r.unfilled)
  const settled = filled + unfilled
  // Same rule as the API's per-facility figure: filled (including completed) over filled plus unfilled.
  const rate = settled === 0 ? null : Math.round((1000 * filled) / settled) / 10
  return (
    <section className="kpis" aria-label="Totals for all facilities">
      <div className="kpi">
        <div className="kpi-label">Fill rate</div>
        <div className="kpi-value">{rate == null ? '-' : `${rate}%`}</div>
        <div className="kpi-note">
          {filled} filled of {settled} settled
        </div>
      </div>
      <div className="kpi">
        <div className="kpi-label">Shifts posted</div>
        <div className="kpi-value">{posted}</div>
        <div className="kpi-note">
          {sum((r) => r.completed)} completed, {sum((r) => r.cancelled)} cancelled
        </div>
      </div>
      <div className="kpi">
        <div className="kpi-label">Open, awaiting a clinician</div>
        <div className="kpi-value">{sum((r) => r.open)}</div>
        <div className="kpi-note">Across {rates.length} facilities</div>
      </div>
      <div className={unfilled > 0 ? 'kpi kpi-alert' : 'kpi'}>
        <div className="kpi-label">Unfilled</div>
        <div className="kpi-value">{unfilled}</div>
        <div className="kpi-note">
          {unfilled > 0 ? 'Listed below, by day' : 'Every settled shift was filled'}
        </div>
      </div>
    </section>
  )
}

function FillRateTable({ rates }: { rates: FillRate[] }) {
  // Facilities with nothing settled yet have no rate; they sort last.
  const sorted = [...rates].sort(
    (a, b) => (a.fillRatePercent ?? Infinity) - (b.fillRatePercent ?? Infinity),
  )
  return (
    <div className="table-wrap">
      <table className="data-table">
        <thead>
          <tr>
            <th scope="col">Facility</th>
            <th scope="col">Shift mix</th>
            <th scope="col" className="num">
              Posted
            </th>
            <th scope="col" className="num">
              Open
            </th>
            <th scope="col" className="num">
              Filled
            </th>
            <th scope="col" className="num">
              Unfilled
            </th>
            <th scope="col" className="num">
              Cancelled
            </th>
            <th scope="col">Fill rate</th>
          </tr>
        </thead>
        <tbody>
          {sorted.map((r) => (
            <tr key={r.facilityId}>
              <td className="strong">{r.facilityName}</td>
              <td>
                <ShiftMix rate={r} />
              </td>
              <td className="num">{r.posted}</td>
              <td className="num">{r.open}</td>
              <td className="num">{r.filled}</td>
              <td className={r.unfilled > 0 ? 'num strong tone-warning' : 'num'}>{r.unfilled}</td>
              <td className="num muted">{r.cancelled}</td>
              <td>
                <FillMeter percent={r.fillRatePercent ?? null} />
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

/** Completed, booked (filled but not yet worked), open and unfilled as one bar. The numbers stay in the table beside it. */
function ShiftMix({ rate }: { rate: FillRate }) {
  const booked = rate.filled - rate.completed
  const total = rate.completed + booked + rate.open + rate.unfilled
  if (total === 0) return <span className="muted">-</span>
  const width = (n: number) => ({ width: `${(100 * n) / total}%` })
  return (
    <div
      className="mixbar"
      role="img"
      aria-label={`${rate.completed} completed, ${booked} booked, ${rate.open} open, ${rate.unfilled} unfilled`}
    >
      <div className="mix-completed" style={width(rate.completed)} />
      <div className="mix-booked" style={width(booked)} />
      <div className="mix-open" style={width(rate.open)} />
      <div className="mix-unfilled" style={width(rate.unfilled)} />
    </div>
  )
}

function FillMeter({ percent }: { percent: number | null }) {
  if (percent == null) return <span className="muted">No settled shifts</span>
  return <Meter value={percent} low={66} high={80} suffix="%" />
}

function UnfilledShifts({
  page,
  loading,
  role,
  onRole,
  onPage,
}: {
  page: ShiftPage
  loading: boolean
  role: Discipline | null
  onRole: (role: Discipline | null) => void
  onPage: (pageNumber: number) => void
}) {
  const rows = page.items

  return (
    <>
      <div className="panel-head">
        <div className="row">
          <h2 id="unfilled-title">Unfilled shifts</h2>
          <span className="count">{page.totalItems}</span>
        </div>
        <div className="chips" role="group" aria-label="Filter by role">
          <button
            type="button"
            className="chip"
            aria-pressed={role === null}
            onClick={() => onRole(null)}
          >
            All
          </button>
          {DISCIPLINES.map((d) => (
            <button
              key={d}
              type="button"
              className="chip"
              aria-pressed={role === d}
              onClick={() => onRole(d)}
            >
              {humanize(d)}
            </button>
          ))}
        </div>
      </div>
      {rows.length === 0 ? (
        <EmptyState>No unfilled shifts.</EmptyState>
      ) : (
        <>
          <PagedRows loading={loading} cols={UNFILLED_COLUMNS} label="Loading unfilled shifts">
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th scope="col">Time</th>
                    <th scope="col">Facility</th>
                    <th scope="col">Unit</th>
                    <th scope="col">Role</th>
                    <th scope="col">
                      <span className="sr-only">Actions</span>
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {groupByDay(rows).map(([day, dayShifts]) => (
                    <DayRows key={day} day={day} shifts={dayShifts} />
                  ))}
                </tbody>
              </table>
            </div>
          </PagedRows>
          <Pager
            pageNumber={page.pageNumber}
            pageSize={page.pageSize}
            totalItems={page.totalItems}
            onPage={onPage}
            busy={loading}
          />
        </>
      )}
    </>
  )
}

function DayRows({ day, shifts }: { day: string; shifts: Shift[] }) {
  return (
    <>
      <tr className="group-row">
        <td colSpan={5}>
          {formatDay(day)} <span className="muted">· {relativeDay(day)}</span>
        </td>
      </tr>
      {shifts.map((s) => (
        <tr key={s.shiftId}>
          <td className="nowrap">
            {formatTime(s.start)} - {formatTime(s.end)}{' '}
            <span className="muted small">{zoneAbbreviation(s.timeZoneId, s.start)}</span>
          </td>
          <td className="strong">{s.facilityName}</td>
          <td>{s.unitName}</td>
          <td>{humanize(s.discipline)}</td>
          <td className="num">
            <Link to={`/eligibility?shift=${s.shiftId}`} className="btn btn-sm">
              Who could work it
            </Link>
          </td>
        </tr>
      ))}
    </>
  )
}

/** Shifts grouped by the facility's own calendar date, in the order the API sent them. */
function groupByDay(shifts: Shift[]): [string, Shift[]][] {
  const days = new Map<string, Shift[]>()
  for (const s of shifts) {
    const day = s.start.slice(0, 10)
    days.set(day, [...(days.get(day) ?? []), s])
  }
  return [...days]
}

function relativeDay(day: string): string {
  const today = todayIso()
  if (day === today) return 'today'
  if (day === addDays(today, -1)) return 'yesterday'
  if (day === addDays(today, 1)) return 'tomorrow'
  const diff = Math.round((Date.parse(day) - Date.parse(today)) / 86_400_000)
  return diff < 0 ? `${-diff} days ago` : `in ${diff} days`
}
