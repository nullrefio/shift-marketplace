import { ChartFrame, DataTable, SERIES_COLORS } from './ChartFrame'
import { formatChartValue, niceTicks, type ChartFormat } from './chartFormat'

export interface LineSeries {
  name: string
  values: (number | null)[]
}

const W = 640
const H = 240
const PAD = { l: 48, r: 56, t: 12, b: 28 }

/**
 * A trend: one 2px line per series on one axis, an end dot with the last value, hairline grid. `comparison` draws the same measure for an
 * earlier period as a muted second line (it is a series in the legend and table). Hover a column of the plot for the values.
 */
export function LineChart({
  labels,
  series,
  comparison,
  format,
  summary,
}: {
  labels: string[]
  series: LineSeries[]
  comparison?: LineSeries
  format: ChartFormat
  summary: string
}) {
  const all = comparison ? [...series, comparison] : series
  const max = Math.max(0, ...all.flatMap((s) => s.values.filter((v): v is number => v !== null)))
  const ticks = niceTicks(max)
  const top = ticks[ticks.length - 1]
  const x = (i: number) =>
    PAD.l + (labels.length <= 1 ? 0 : (i / (labels.length - 1)) * (W - PAD.l - PAD.r))
  const y = (v: number) => PAD.t + (1 - v / top) * (H - PAD.t - PAD.b)
  const path = (values: (number | null)[]) => {
    let d = ''
    values.forEach((v, i) => {
      if (v === null) return
      d += `${d && values[i - 1] !== null ? 'L' : 'M'}${x(i).toFixed(1)} ${y(v).toFixed(1)}`
    })
    return d
  }
  const step = Math.ceil(labels.length / 8)

  return (
    <ChartFrame
      summary={summary}
      legend={all.map((s) => s.name)}
      table={
        <DataTable
          labels={labels}
          names={all.map((s) => s.name)}
          rows={labels.map((_, i) => all.map((s) => s.values[i] ?? null))}
          format={format}
        />
      }
    >
      <svg viewBox={`0 0 ${W} ${H}`} focusable="false">
        {ticks.map((t) => (
          <g key={t}>
            <line className="chart-grid" x1={PAD.l} x2={W - PAD.r} y1={y(t)} y2={y(t)} />
            <text className="chart-axis-text" x={PAD.l - 8} y={y(t) + 4} textAnchor="end">
              {formatChartValue(t, format)}
            </text>
          </g>
        ))}
        {labels.map((l, i) =>
          i % step === 0 ? (
            <text key={l + i} className="chart-axis-text" x={x(i)} y={H - 8} textAnchor="middle">
              {l}
            </text>
          ) : null,
        )}
        {all.map((s, si) => {
          const color =
            s === comparison ? 'var(--color-text-muted)' : SERIES_COLORS[si % SERIES_COLORS.length]
          const last = s.values
            .map((v, i) => (v === null ? -1 : i))
            .reduce((a, b) => Math.max(a, b), -1)
          return (
            <g key={s.name}>
              <path
                d={path(s.values)}
                fill="none"
                stroke={color}
                strokeWidth={2}
                strokeLinejoin="round"
                strokeLinecap="round"
              />
              {last >= 0 && (
                <>
                  <circle
                    cx={x(last)}
                    cy={y(s.values[last]!)}
                    r={5}
                    fill={color}
                    stroke="var(--color-surface)"
                    strokeWidth={2}
                  />
                  <text className="chart-value-text" x={x(last) + 10} y={y(s.values[last]!) + 4}>
                    {formatChartValue(s.values[last]!, format)}
                  </text>
                </>
              )}
            </g>
          )
        })}
        {labels.map((l, i) => (
          <rect
            key={`hit-${l}-${i}`}
            className="chart-hit"
            x={x(i) - (W - PAD.l - PAD.r) / Math.max(1, labels.length - 1) / 2}
            y={PAD.t}
            width={(W - PAD.l - PAD.r) / Math.max(1, labels.length - 1)}
            height={H - PAD.t - PAD.b}
            tabIndex={-1}
          >
            <title>{`${l}: ${all.map((s) => `${s.name} ${s.values[i] === null || s.values[i] === undefined ? '-' : formatChartValue(s.values[i]!, format)}`).join(', ')}`}</title>
          </rect>
        ))}
      </svg>
    </ChartFrame>
  )
}
