import { Link } from 'react-router-dom'
import { EmptyState, ErrorState, Spinner } from './ui'
import { useAuth } from '../auth/auth'
import { formatDate } from '../lib/format'
import { useFacilityForecast } from '../lib/queries'
import { describeExpected, groupWeek, postFromForecast, unitTypeLabel } from '../lib/forecast'
import type { ForecastWeek } from '../lib/api'

const DAYS = ['Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday', 'Sunday'] as const

/** The facility's next four weeks: what it usually needs each day, by unit and shift, with a likely range and a way to start a post from it. */
export function ForecastPanel({ facilityId }: { facilityId: string }) {
  const { can } = useAuth()
  const forecast = useFacilityForecast(facilityId)
  return (
    <section className="panel" aria-labelledby="forecast-title">
      <div className="panel-head">
        <div>
          <h2 id="forecast-title">Next month</h2>
          <p>
            What you can expect to need, from the last {forecast.data?.historyWeeks || 12} weeks
            {forecast.data?.usesLastYear && ' and the same weeks last year'}. The range is the
            middle half of recent weeks.
          </p>
        </div>
      </div>
      {forecast.isPending && (
        <div className="panel-body">
          <Spinner label="Loading forecast" />
        </div>
      )}
      {forecast.isError && (
        <div className="panel-body">
          <ErrorState error={forecast.error} retry={() => void forecast.refetch()} />
        </div>
      )}
      {forecast.data && forecast.data.weeks.every((w) => w.rows.length === 0) && (
        <EmptyState>There is not enough history yet to forecast.</EmptyState>
      )}
      {forecast.data?.weeks.map((week) => (
        <WeekTable key={week.weekStart} week={week} canPost={can('ShiftPost')} />
      ))}
    </section>
  )
}

function WeekTable({ week, canPost }: { week: ForecastWeek; canPost: boolean }) {
  const groups = groupWeek(week)
  if (groups.length === 0) return null
  const byDay = (rows: ForecastWeek['rows'], day: string) => rows.find((r) => r.dayOfWeek === day)
  return (
    <div className="table-wrap">
      <table className="data-table">
        <caption className="forecast-week">
          Week of {formatDate(week.weekStart)}: about {Math.round(week.expectedShifts)} shifts
        </caption>
        <thead>
          <tr>
            <th scope="col">Unit and shift</th>
            {DAYS.map((d) => (
              <th scope="col" key={d} className="num">
                {d.slice(0, 3)}
              </th>
            ))}
            {canPost && (
              <th scope="col">
                <span className="sr-only">Post</span>
              </th>
            )}
          </tr>
        </thead>
        <tbody>
          {groups.map((g) => (
            <tr key={`${g.unitType}|${g.shiftType}`}>
              <th scope="row">
                {unitTypeLabel(g.unitType)}, {g.shiftType.toLowerCase()}
              </th>
              {DAYS.map((d) => {
                const row = byDay(g.rows, d)
                return (
                  <td key={d} className="num">
                    {row ? describeExpected(row) : '-'}
                  </td>
                )
              })}
              {canPost && (
                <td>
                  <Link
                    className="btn btn-sm"
                    to={postFromForecast(g)}
                    aria-label={`Post ${unitTypeLabel(g.unitType)} ${g.shiftType.toLowerCase()} shifts for the week of ${formatDate(week.weekStart)} from the forecast`}
                  >
                    Post from forecast
                  </Link>
                </td>
              )}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
