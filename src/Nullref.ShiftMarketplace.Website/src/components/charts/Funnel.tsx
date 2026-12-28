import { ChartFrame, DataTable } from './ChartFrame'
import { formatChartValue } from './chartFormat'

/** Steps of a process as bars sized against the first step, each with its count, its share of the first step and of the step before. */
export function Funnel({
  steps,
  summary,
}: {
  steps: { label: string; value: number }[]
  summary: string
}) {
  const first = steps[0]?.value || 0
  return (
    <ChartFrame
      summary={summary}
      table={
        <DataTable
          labels={steps.map((s) => s.label)}
          names={['Count']}
          rows={steps.map((s) => [s.value])}
          format="count"
        />
      }
    >
      <div className="chart-funnel">
        {steps.map((s, i) => {
          const ofFirst = first ? Math.round((1000 * s.value) / first) / 10 : 0
          const ofPrev =
            i > 0 && steps[i - 1].value
              ? Math.round((1000 * s.value) / steps[i - 1].value) / 10
              : null
          return (
            <div className="chart-funnel-row" key={s.label} title={`${s.label}: ${s.value}`}>
              <span>{s.label}</span>
              <div>
                <div
                  className="chart-funnel-bar"
                  style={{ width: `${first ? Math.max(0.5, (100 * s.value) / first) : 0}%` }}
                />
                <span className="chart-funnel-note">
                  <strong>{formatChartValue(s.value, 'count')}</strong> · {ofFirst}% of{' '}
                  {steps[0].label.toLowerCase()}
                  {ofPrev !== null && ` · ${ofPrev}% of previous`}
                </span>
              </div>
            </div>
          )
        })}
      </div>
    </ChartFrame>
  )
}
