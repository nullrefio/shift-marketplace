import { useState, type ReactNode } from 'react'
import { Link } from 'react-router-dom'
import {
  BarChart,
  Funnel,
  Heatmap,
  LineChart,
  Sparkline,
  formatChartValue,
} from '../components/charts'
import { KpiSkeleton } from '../components/Skeleton'
import { EmptyState, ErrorState, Field, Spinner } from '../components/ui'
import { useAuth } from '../auth/auth'
import { formatDate, formatDateTime, humanize } from '../lib/format'
import {
  useFillRateReport,
  useFinancials,
  useFacilities,
  useIncentiveEffect,
  useOfferFunnel,
  useEscalationFill,
  useAgencyForecast,
  useReliability,
  useSupplyDepth,
  useTimeToFill,
  useUnmetDemand,
} from '../lib/queries'
import { PERIODS, periodRange, previousRange, trendRange, type PeriodKey } from '../lib/periods'
import {
  SHIFT_TYPES,
  WEEKDAYS,
  changePercent,
  demandGrid,
  summariseIncentive,
  topDemandCells,
} from '../lib/executive'
import { shortfallHeadline } from '../lib/forecast'
import type { AgencyForecast, ReliabilityReport } from '../lib/api'
import type { UseQueryResult } from '@tanstack/react-query'

const MAX_AT_RISK = 10

/** The agency's executive view: money, fill, speed and where demand goes unmet, for a period and optionally one facility. */
export default function ExecutiveOverview() {
  const { can } = useAuth()
  const [period, setPeriod] = useState<PeriodKey>('this-month')
  const [facilityId, setFacilityId] = useState('')
  const facilities = useFacilities()
  const range = periodRange(period)
  const base = { ...range, facilityId: facilityId || undefined }
  const before = { ...previousRange(range), facilityId: facilityId || undefined }
  const trend = { ...trendRange(range), facilityId: facilityId || undefined }

  const money = useFinancials(base)
  const moneyBefore = useFinancials(before)
  const monthly = useFinancials({ ...trend, groupBy: 'Month' })
  const byFacility = useFinancials({ ...base, groupBy: 'Facility' })
  const fill = useFillRateReport(base)
  const fillBefore = useFillRateReport(before)
  const fillMonthly = useFillRateReport({ ...trend, groupBy: 'Month' })
  const fillByLead = useFillRateReport({ ...base, groupBy: 'LeadTime' })
  const ttf = useTimeToFill(base)
  const ttfBefore = useTimeToFill(before)
  const unmet = useUnmetDemand(base)
  const depth = useSupplyDepth(base)
  const incentive = useIncentiveEffect(base)
  const funnel = useOfferFunnel(base)
  const escalationFill = useEscalationFill(base)
  const forecast = useAgencyForecast()
  const relFacility = useReliability({ ...base, groupBy: 'Facility' })
  const relClinician = useReliability({ ...base, groupBy: 'Clinician' })
  const showMargin = can('MarginView')

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Overview</h1>
          <p>
            {formatDate(range.from)} to {formatDate(range.to)}
            {facilityId && facilities.data
              ? `, ${facilities.data.find((f) => f.facilityId === facilityId)?.name ?? ''}`
              : ', all facilities'}
          </p>
        </div>
        <div className="page-tools">
          <Field label="Period">
            {(id) => (
              <select
                id={id}
                value={period}
                onChange={(e) => setPeriod(e.target.value as PeriodKey)}
              >
                {PERIODS.map((p) => (
                  <option key={p.key} value={p.key}>
                    {p.label}
                  </option>
                ))}
              </select>
            )}
          </Field>
          <Field label="Facility">
            {(id) => (
              <select id={id} value={facilityId} onChange={(e) => setFacilityId(e.target.value)}>
                <option value="">All facilities</option>
                {facilities.data?.map((f) => (
                  <option key={f.facilityId} value={f.facilityId}>
                    {f.name}
                  </option>
                ))}
              </select>
            )}
          </Field>
        </div>
      </div>

      {money.isPending || fill.isPending || ttf.isPending ? (
        <KpiSkeleton count={5} />
      ) : money.isError || fill.isError || ttf.isError ? (
        <ErrorState
          error={money.error ?? fill.error ?? ttf.error}
          retry={() => {
            void money.refetch()
            void fill.refetch()
            void ttf.refetch()
          }}
        />
      ) : (
        <section className="kpis kpis-5" aria-label="Key figures">
          <Kpi
            label="Revenue"
            value={formatChartValue(money.data.totals.revenue, 'currency')}
            note={
              money.data.totals.floatPoolHours > 0
                ? `Includes ${formatChartValue(money.data.totals.platformFees, 'currency')} in fees on ${money.data.totals.floatPoolHours} hours your own pool worked`
                : undefined
            }
            change={changePercent(money.data.totals.revenue, moneyBefore.data?.totals.revenue)}
            spark={monthly.data?.rows.map((r) => r.revenue)}
            sparkLabel="Revenue by month"
          />
          {showMargin && (
            <Kpi
              label="Gross margin"
              value={
                money.data.totals.grossMargin == null
                  ? '-'
                  : formatChartValue(money.data.totals.grossMargin, 'currency')
              }
              note={
                money.data.totals.marginPercent == null
                  ? undefined
                  : `${money.data.totals.marginPercent}% of revenue`
              }
              change={changePercent(
                money.data.totals.grossMargin,
                moneyBefore.data?.totals.grossMargin,
              )}
              spark={monthly.data?.rows.map((r) => r.grossMargin ?? 0)}
              sparkLabel="Gross margin by month"
            />
          )}
          <Kpi
            label="Fill rate"
            value={
              fill.data.totals.fillRatePercent == null
                ? '-'
                : `${fill.data.totals.fillRatePercent}%`
            }
            note={`${fill.data.totals.filled} filled, ${fill.data.totals.unfilled} unfilled`}
            change={changePercent(
              fill.data.totals.fillRatePercent,
              fillBefore.data?.totals.fillRatePercent,
            )}
            spark={fillMonthly.data?.rows.map((r) => r.fillRatePercent ?? 0)}
            sparkLabel="Fill rate by month"
          />
          <Kpi
            label="Median time to fill"
            value={
              ttf.data.overall.medianHours == null
                ? '-'
                : formatChartValue(ttf.data.overall.medianHours, 'hours')
            }
            note={`${ttf.data.overall.count} shifts filled`}
            change={changePercent(
              ttf.data.overall.medianHours,
              ttfBefore.data?.overall.medianHours,
            )}
            lowerIsBetter
          />
          <Kpi
            label="Missed revenue"
            alert={money.data.totals.missedRevenue > 0}
            value={formatChartValue(money.data.totals.missedRevenue, 'currency')}
            note={`${money.data.totals.missedShifts} shifts nobody worked`}
            change={changePercent(
              money.data.totals.missedRevenue,
              moneyBefore.data?.totals.missedRevenue,
            )}
            lowerIsBetter
            spark={monthly.data?.rows.map((r) => r.missedRevenue)}
            sparkLabel="Missed revenue by month"
          />
        </section>
      )}

      <div className="grid-2">
        <Panel title="Revenue and margin by month" query={monthly}>
          {(d) =>
            d.rows.length === 0 ? (
              <EmptyState>No worked shifts in these months.</EmptyState>
            ) : (
              <LineChart
                labels={d.rows.map((r) => r.label)}
                series={[
                  { name: 'Revenue', values: d.rows.map((r) => r.revenue) },
                  ...(showMargin
                    ? [{ name: 'Gross margin', values: d.rows.map((r) => r.grossMargin ?? null) }]
                    : []),
                ]}
                format="currency"
                summary={`Revenue by month, from ${formatChartValue(d.rows[0].revenue, 'currency')} in ${d.rows[0].label} to ${formatChartValue(d.rows[d.rows.length - 1].revenue, 'currency')} in ${d.rows[d.rows.length - 1].label}`}
              />
            )
          }
        </Panel>
        {showMargin && (
          <Panel title="Margin by facility" query={byFacility}>
            {(d) => {
              const rows = d.rows.filter((r) => r.marginPercent != null)
              return rows.length === 0 ? (
                <EmptyState>No margin to show for this period.</EmptyState>
              ) : (
                <BarChart
                  orientation="horizontal"
                  names={['Margin']}
                  format="percent"
                  data={[...rows]
                    .sort((a, b) => (b.marginPercent ?? 0) - (a.marginPercent ?? 0))
                    .map((r) => ({ label: r.label, values: [r.marginPercent ?? 0] }))}
                  summary={`Gross margin percent for ${rows.length} facilities`}
                />
              )
            }}
          </Panel>
        )}
        <Panel title="Fill rate by lead time" query={fillByLead}>
          {(d) =>
            d.rows.length === 0 ? (
              <EmptyState>No settled shifts in this period.</EmptyState>
            ) : (
              <BarChart
                names={['Fill rate']}
                format="percent"
                data={d.rows.map((r) => ({ label: r.label, values: [r.fillRatePercent ?? 0] }))}
                summary="Fill rate by how far ahead the shift was posted"
              />
            )
          }
        </Panel>
        <Panel title="Where demand goes unmet" query={unmet}>
          {(d) =>
            d.totalUnfilled === 0 ? (
              <EmptyState>Every shift in this period was filled.</EmptyState>
            ) : (
              <>
                <div data-demo="unmet-heatmap">
                  <Heatmap
                    rows={[...SHIFT_TYPES]}
                    columns={WEEKDAYS.map((w) => w.slice(0, 3))}
                    values={demandGrid(d)}
                    summary={`${d.totalUnfilled} unfilled shifts by shift type and day of the week`}
                  />
                </div>
                <ul className="plain-list">
                  {topDemandCells(d).map((line) => (
                    <li key={line}>{line}</li>
                  ))}
                </ul>
              </>
            )
          }
        </Panel>
      </div>

      <Panel
        title="Shifts at risk"
        note="Open shifts in the next 72 hours with few clinicians who could work them"
        query={depth}
      >
        {(d) =>
          d.thin.length === 0 ? (
            <EmptyState>No open shift in the next 72 hours is short of clinicians.</EmptyState>
          ) : (
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th scope="col">Starts</th>
                    <th scope="col">Facility</th>
                    <th scope="col">Role</th>
                    <th scope="col" className="num">
                      Could work it
                    </th>
                    <th scope="col">
                      <span className="sr-only">Actions</span>
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {d.thin.slice(0, MAX_AT_RISK).map((s) => (
                    <tr key={s.shiftId}>
                      <td className="nowrap">{formatDateTime(s.start)}</td>
                      <td className="strong">{s.facilityName}</td>
                      <td>{humanize(s.discipline)}</td>
                      <td className="num tone-warning strong">{s.eligibleCount}</td>
                      <td className="num">
                        <Link to={`/board/${s.shiftId}`} className="btn btn-sm">
                          Open on the board
                        </Link>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
              {d.thin.length > MAX_AT_RISK && (
                <p className="muted small">
                  Showing the {MAX_AT_RISK} soonest of {d.thin.length}. The rest are on the fill
                  board.
                </p>
              )}
            </div>
          )
        }
      </Panel>

      <div className="grid-2">
        <Panel title="Incentives" query={incentive}>
          {(d) => {
            const s = summariseIncentive(d)
            if (s.withPercent == null || s.withoutPercent == null)
              return <EmptyState>Not enough shifts with and without an incentive yet.</EmptyState>
            return (
              <p className="callout">
                Shifts with an incentive filled <strong>{s.withPercent}%</strong> of the time
                against <strong>{s.withoutPercent}%</strong> without
                {s.hoursFaster != null && s.hoursFaster > 0 && (
                  <>
                    , and filled <strong>{formatChartValue(s.hoursFaster, 'hours')}</strong> faster
                  </>
                )}
                . Compared inside the same lead time, so rush shifts are not set against ones posted
                weeks ahead.
              </p>
            )
          }}
        </Panel>
        <Panel title="Offer funnel" query={funnel}>
          {(d) =>
            d.totals.offered === 0 ? (
              <EmptyState>No offers went out in this period.</EmptyState>
            ) : (
              <Funnel
                steps={[
                  { label: 'Offered', value: d.totals.offered },
                  { label: 'Viewed', value: d.totals.viewed },
                  { label: 'Acted on', value: d.totals.acted },
                  { label: 'Booked', value: d.totals.booked },
                  { label: 'Worked', value: d.totals.worked },
                ]}
                summary={`${d.totals.offered} offers, ${d.totals.booked} booked, ${d.totals.worked} worked`}
              />
            )
          }
        </Panel>
        <Panel
          title="Expected shortfall"
          note="Demand over the next four weeks against the most shifts the pool has filled in a recent week"
          query={forecast}
        >
          {(d) =>
            d.weeks.every((w) => w.rows.length === 0) ? (
              <EmptyState>There is not enough history yet to forecast.</EmptyState>
            ) : (
              <ShortfallTable weeks={d.weeks} />
            )
          }
        </Panel>
        <Panel
          title="Filled at which step"
          note="Shifts at facilities that run an escalation plan"
          query={escalationFill}
        >
          {(d) =>
            d.filledTotal === 0 ? (
              <EmptyState>No shift under an escalation plan was filled in this period.</EmptyState>
            ) : (
              <BarChart
                orientation="horizontal"
                names={['Shifts filled']}
                format="percent"
                data={d.rows.map((r) => ({ label: r.label, values: [r.percent] }))}
                summary={`${d.filledTotal} filled shifts, by the escalation step they were filled after`}
              />
            )
          }
        </Panel>
      </div>

      <div className="stack">
        <Panel title="Reliability by facility" note="Worst no-show rate first" query={relFacility}>
          {(d) => <ReliabilityTable report={d} />}
        </Panel>
        <Panel
          title="Reliability by clinician"
          note="Worst no-show rate first"
          query={relClinician}
        >
          {(d) => <ReliabilityTable report={d} />}
        </Panel>
      </div>
    </>
  )
}

function Kpi({
  label,
  value,
  note,
  change,
  spark,
  sparkLabel,
  alert,
  lowerIsBetter,
}: {
  label: string
  value: string
  note?: string
  change: number | null
  spark?: number[]
  sparkLabel?: string
  alert?: boolean
  lowerIsBetter?: boolean
}) {
  return (
    <div
      className={alert ? 'kpi kpi-alert' : 'kpi'}
      data-demo={`kpi-${label.toLowerCase().replace(/[^a-z]+/g, '-')}`}
    >
      <div className="kpi-label">{label}</div>
      <div className="kpi-value">{value}</div>
      {note && <div className="kpi-note">{note}</div>}
      <div className="kpi-note kpi-change">
        {change == null
          ? 'No previous period to compare'
          : change === 0
            ? 'Same as the previous period'
            : `${change > 0 ? 'Up' : 'Down'} ${Math.abs(change)}% on the previous period${
                lowerIsBetter ? (change > 0 ? ' (worse)' : ' (better)') : ''
              }`}
      </div>
      {spark && spark.length > 1 && sparkLabel && <Sparkline values={spark} summary={sparkLabel} />}
    </div>
  )
}

function Panel<T>({
  title,
  note,
  query,
  children,
}: {
  title: string
  note?: string
  query: UseQueryResult<T>
  children: (data: T) => ReactNode
}) {
  return (
    <section className="panel" aria-label={title}>
      <div className="panel-head">
        <div>
          <h2>{title}</h2>
          {note && <p>{note}</p>}
        </div>
      </div>
      <div className="panel-body">
        {query.isPending ? (
          <Spinner label={`Loading ${title.toLowerCase()}`} />
        ) : query.isError ? (
          <ErrorState error={query.error} retry={() => void query.refetch()} />
        ) : (
          children(query.data)
        )}
      </div>
    </section>
  )
}

function ShortfallTable({ weeks }: { weeks: AgencyForecast['weeks'] }) {
  return (
    <div className="table-wrap">
      <table className="data-table">
        <thead>
          <tr>
            <th scope="col">Week of</th>
            <th scope="col">Biggest gap</th>
            <th scope="col" className="num">
              Shifts short
            </th>
          </tr>
        </thead>
        <tbody>
          {weeks.map((w, i) => {
            const headline = shortfallHeadline(w)
            return (
              <tr key={w.weekStart}>
                <td className="nowrap">
                  Week {i + 1}, {formatDate(w.weekStart)}
                </td>
                <td>
                  {headline ? `Expected shortfall: ${headline}` : 'The pool is expected to cope'}
                </td>
                <td className="num">{w.shortfall}</td>
              </tr>
            )
          })}
        </tbody>
      </table>
    </div>
  )
}

function ReliabilityTable({ report }: { report: ReliabilityReport }) {
  const rows = [...report.rows]
    .filter((r) => r.bookings > 0)
    .sort((a, b) => (b.noShowPercent ?? 0) - (a.noShowPercent ?? 0) || b.noShows - a.noShows)
    .slice(0, 8)
  if (rows.length === 0) return <EmptyState>No bookings in this period.</EmptyState>
  return (
    <div className="table-wrap">
      <table className="data-table">
        <thead>
          <tr>
            <th scope="col">Name</th>
            <th scope="col" className="num">
              Bookings
            </th>
            <th scope="col" className="num">
              No-shows
            </th>
            <th scope="col" className="num">
              Late cancels
            </th>
            <th scope="col" className="num">
              Late check-ins
            </th>
          </tr>
        </thead>
        <tbody>
          {rows.map((r) => (
            <tr key={r.key}>
              <td className="strong">{r.label}</td>
              <td className="num">{r.bookings}</td>
              <td className={r.noShows > 0 ? 'num tone-warning strong' : 'num'}>
                {r.noShows}
                {r.noShowPercent != null && <span className="muted"> ({r.noShowPercent}%)</span>}
              </td>
              <td className="num">{r.lateCancels}</td>
              <td className="num">{r.lateCheckIns}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
