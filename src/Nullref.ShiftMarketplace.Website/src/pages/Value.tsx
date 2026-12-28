import { Link } from 'react-router-dom'
import { BudgetEditor } from '../components/BudgetEditor'
import { ForecastPanel } from '../components/ForecastPanel'
import { KpiSkeleton } from '../components/Skeleton'
import { EmptyState, ErrorState, Field, Spinner } from '../components/ui'
import { useAuth } from '../auth/auth'
import { formatChartValue } from '../components/charts'
import { formatDate, formatMoney } from '../lib/format'
import { useFacilityValue } from '../lib/queries'
import { useFacilityChoice } from '../lib/useFacilityChoice'
import { PERIOD_LABELS, listDisciplines, savingsSentence } from '../lib/value'
import type { BudgetLine } from '../lib/api'

/** What the facility gets from using Shift Marketplace: savings against its own baseline, spend against its budget, and how well its shifts fill. */
export default function Value() {
  const { can } = useAuth()
  const { facilityId, own, facilities, chosen, setChosen } = useFacilityChoice()
  const value = useFacilityValue(facilityId)

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Value</h1>
          <p>
            {value.data
              ? `${value.data.facilityName}, as of ${formatDate(value.data.asOf)}`
              : 'Savings, budget and how your shifts are filling'}
          </p>
        </div>
        {!own && (
          <div className="page-tools">
            <Field label="Facility">
              {(id) => (
                <select id={id} value={chosen} onChange={(e) => setChosen(e.target.value)}>
                  {facilities.data?.map((f) => (
                    <option key={f.facilityId} value={f.facilityId}>
                      {f.name}
                    </option>
                  ))}
                </select>
              )}
            </Field>
          </div>
        )}
      </div>

      {!facilityId || value.isPending ? (
        <>
          <KpiSkeleton count={4} />
          <Spinner label="Loading value" />
        </>
      ) : value.isError ? (
        <ErrorState error={value.error} retry={() => void value.refetch()} />
      ) : (
        <>
          {value.data.disciplinesWithoutBaseline.length > 0 && (
            <section className="callout-panel" role="status">
              <strong>Savings need a baseline.</strong>{' '}
              {can('BaselineManage') ? (
                <>
                  Enter what {listDisciplines(value.data.disciplinesWithoutBaseline)} shifts would
                  cost without Shift Marketplace under{' '}
                  <Link to="/facilities">Rates and baseline</Link>.
                </>
              ) : (
                <>
                  Ask your agency account manager to enter what{' '}
                  {listDisciplines(value.data.disciplinesWithoutBaseline)} shifts would cost without
                  Shift Marketplace. Savings are not estimated until then.
                </>
              )}
            </section>
          )}

          <section className="kpis" aria-label="Savings">
            {value.data.savings.map((p) => (
              <div className="kpi" key={p.period}>
                <div className="kpi-label">Saved, {PERIOD_LABELS[p.period]?.toLowerCase()}</div>
                <div className="kpi-value">{p.savings == null ? '-' : formatMoney(p.savings)}</div>
                <div className="kpi-note">
                  {savingsSentence(p, formatMoney) ?? 'No baseline covers these shifts'}
                </div>
                {p.floatPoolHours > 0 && (
                  <div className="kpi-note">
                    {p.floatPoolHours} of those hours were filled by your own float pool
                    {p.floatPoolSavings != null && `, worth ${formatMoney(p.floatPoolSavings)}`}
                  </div>
                )}
                <div className="kpi-note">
                  Spent {formatMoney(p.spend)} over {p.billedHours} hours
                  {p.shiftsWithoutBaseline > 0 &&
                    `; ${p.shiftsWithoutBaseline} shifts have no baseline and are left out`}
                </div>
              </div>
            ))}
          </section>

          <section className="kpis" aria-label="This quarter">
            <div className="kpi">
              <div className="kpi-label">Fill rate, this quarter</div>
              <div className="kpi-value">
                {value.data.fillRate.fillRatePercent == null
                  ? '-'
                  : `${value.data.fillRate.fillRatePercent}%`}
              </div>
              <div className="kpi-note">
                {value.data.fillRate.filled} filled, {value.data.fillRate.unfilled} unfilled
              </div>
            </div>
            <div className="kpi">
              <div className="kpi-label">Median time to fill</div>
              <div className="kpi-value">
                {value.data.medianHoursToFill == null
                  ? '-'
                  : formatChartValue(value.data.medianHoursToFill, 'hours')}
              </div>
              <div className="kpi-note">From posting to the first booking</div>
            </div>
            <div className="kpi">
              <div className="kpi-label">Favourites&apos; share of hours</div>
              <div className="kpi-value">
                {value.data.favouriteHoursPercent == null
                  ? '-'
                  : `${value.data.favouriteHoursPercent}%`}
              </div>
              <div className="kpi-note">Hours worked by clinicians you have favourited</div>
            </div>
            <div className="kpi">
              <div className="kpi-label">No-shows</div>
              <div className="kpi-value">
                {value.data.reliability.noShowPercent == null
                  ? '-'
                  : `${value.data.reliability.noShowPercent}%`}
              </div>
              <div className="kpi-note">
                {value.data.reliability.noShows} of {value.data.reliability.bookings} bookings,{' '}
                {value.data.reliability.lateCancels} late{' '}
                {value.data.reliability.lateCancels === 1 ? 'cancellation' : 'cancellations'}
              </div>
            </div>
          </section>

          <section className="panel" aria-labelledby="spend-title">
            <div className="panel-head">
              <div>
                <h2 id="spend-title">Spend against budget this month</h2>
                <p>
                  The projection is worked, plus booked, plus posted shifts at their bill rate, as
                  if every open shift fills.
                </p>
              </div>
            </div>
            {value.data.budget.every((l) => l.budget == null) && (
              <EmptyState>
                No budget is set for this month.
                {can('BudgetManage') &&
                  ' Set one below to see a meter and a warning before posting.'}
              </EmptyState>
            )}
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th scope="col">Unit</th>
                    <th scope="col">Spend against budget</th>
                    <th scope="col" className="num">
                      Worked
                    </th>
                    <th scope="col" className="num">
                      Booked
                    </th>
                    <th scope="col" className="num">
                      Open
                    </th>
                    <th scope="col" className="num">
                      Projected
                    </th>
                    <th scope="col" className="num">
                      Budget
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {value.data.budget.map((line) => (
                    <BudgetRow key={line.facilityUnitId ?? 'facility'} line={line} />
                  ))}
                </tbody>
              </table>
            </div>
          </section>

          {can('ShiftPost') && facilityId && <ForecastPanel facilityId={facilityId} />}

          {can('BudgetManage') && facilityId && <BudgetEditor facilityId={facilityId} />}
        </>
      )}
    </>
  )
}

function BudgetRow({ line }: { line: BudgetLine }) {
  const percent = line.projectedPercentOfBudget
  const worked = line.budget ? Math.min(100, (100 * line.worked) / line.budget) : 0
  const booked = line.budget ? Math.min(100 - worked, (100 * line.booked) / line.budget) : 0
  const open = line.budget ? Math.min(100 - worked - booked, (100 * line.open) / line.budget) : 0
  return (
    <tr>
      <td className="strong">{line.name}</td>
      <td>
        {line.budget == null ? (
          <span className="muted">No budget</span>
        ) : (
          <div
            className="spendbar"
            role="img"
            aria-label={`${formatMoney(line.worked)} worked, ${formatMoney(line.booked)} booked and ${formatMoney(line.open)} open against a budget of ${formatMoney(line.budget)}`}
          >
            <div className="spendbar-track" aria-hidden="true">
              <div className="spendbar-worked" style={{ width: `${worked}%` }} />
              <div className="spendbar-booked" style={{ width: `${booked}%` }} />
              <div className="spendbar-open" style={{ width: `${open}%` }} />
            </div>
            <span
              className={line.overBudget ? 'spendbar-text tone-warning strong' : 'spendbar-text'}
            >
              {percent}% projected{line.overBudget ? ', over budget' : ''}
            </span>
          </div>
        )}
      </td>
      <td className="num">{formatMoney(line.worked)}</td>
      <td className="num">{formatMoney(line.booked)}</td>
      <td className="num">{formatMoney(line.open)}</td>
      <td className={line.overBudget ? 'num strong tone-warning' : 'num strong'}>
        {formatMoney(line.projected)}
      </td>
      <td className="num">{formatMoney(line.budget)}</td>
    </tr>
  )
}
