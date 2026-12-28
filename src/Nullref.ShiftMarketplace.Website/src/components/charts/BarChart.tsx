import { ChartFrame, DataTable, SERIES_COLORS } from './ChartFrame'
import { formatChartValue, niceTicks, type ChartFormat } from './chartFormat'

export interface BarDatum {
  label: string
  /** One value per name in `names`; more than one is stacked when `stacked` is set, otherwise grouped. */
  values: number[]
}

const MAX_THICK = 24
const GAP = 2
const R = 4

/** A bar whose data-end is rounded by 4px and whose baseline end is square. */
function barPath(x: number, y: number, w: number, h: number, dir: 'up' | 'right'): string {
  const r = Math.min(R, w / 2, h)
  if (h <= 0 || w <= 0) return ''
  return dir === 'up'
    ? `M${x} ${y + h}V${y + r}Q${x} ${y} ${x + r} ${y}H${x + w - r}Q${x + w} ${y} ${x + w} ${y + r}V${y + h}Z`
    : `M${x} ${y}H${x + h - r}Q${x + h} ${y} ${x + h} ${y + r}V${y + w - r}Q${x + h} ${y + w} ${x + h - r} ${y + w}H${x}Z`
}

/**
 * Vertical or horizontal bars, single, grouped or stacked: at most 24px thick, a 2px surface gap between touching marks, values at the tip of a
 * single series (stacked totals are in the tooltip and table), and a legend from two series up.
 */
export function BarChart({
  data,
  names,
  orientation = 'vertical',
  stacked = false,
  format,
  summary,
}: {
  data: BarDatum[]
  names: string[]
  orientation?: 'vertical' | 'horizontal'
  stacked?: boolean
  format: ChartFormat
  summary: string
}) {
  const horizontal = orientation === 'horizontal'
  const totals = data.map((d) =>
    stacked ? d.values.reduce((a, b) => a + b, 0) : Math.max(0, ...d.values),
  )
  const ticks = niceTicks(Math.max(0, ...totals))
  const top = ticks[ticks.length - 1]
  const labelW = horizontal ? 160 : 0
  const slot = horizontal ? 34 : 0
  const W = 640
  const H = horizontal ? Math.max(80, data.length * slot + 30) : 240
  const plotL = horizontal ? labelW : 48
  const plotR = W - (horizontal ? 56 : 12)
  const plotT = 8
  const plotB = H - (horizontal ? 24 : 28)
  const len = (v: number) =>
    horizontal ? ((plotR - plotL) * v) / top : ((plotB - plotT) * v) / top
  const band = horizontal ? slot : (plotR - plotL) / Math.max(1, data.length)
  const thick = Math.min(
    MAX_THICK,
    band - 6,
    stacked || names.length === 1 ? MAX_THICK : (band - 6) / names.length - GAP,
  )

  return (
    <ChartFrame
      summary={summary}
      legend={names}
      table={
        <DataTable
          labels={data.map((d) => d.label)}
          names={names}
          rows={data.map((d) => d.values)}
          format={format}
        />
      }
    >
      <svg viewBox={`0 0 ${W} ${H}`} focusable="false">
        {ticks.map((t) =>
          horizontal ? (
            <g key={t}>
              <line
                className="chart-grid"
                x1={plotL + len(t)}
                x2={plotL + len(t)}
                y1={plotT}
                y2={plotB}
              />
              <text className="chart-axis-text" x={plotL + len(t)} y={H - 6} textAnchor="middle">
                {formatChartValue(t, format)}
              </text>
            </g>
          ) : (
            <g key={t}>
              <line
                className="chart-grid"
                x1={plotL}
                x2={plotR}
                y1={plotB - len(t)}
                y2={plotB - len(t)}
              />
              <text
                className="chart-axis-text"
                x={plotL - 8}
                y={plotB - len(t) + 4}
                textAnchor="end"
              >
                {formatChartValue(t, format)}
              </text>
            </g>
          ),
        )}
        {data.map((d, i) => {
          const center = (horizontal ? plotT : plotL) + band * i + band / 2
          const groupThick = stacked ? thick : thick * names.length + GAP * (names.length - 1)
          let offset = 0
          const total = totals[i]
          const tip = `${d.label}: ${names.map((n, k) => `${n} ${formatChartValue(d.values[k] ?? 0, format)}`).join(', ')}`
          return (
            <g key={`${d.label}-${i}`}>
              {d.values.map((v, k) => {
                const size = len(v)
                let pos: number
                let from: number
                if (stacked) {
                  from = offset
                  offset += size + (size > 0 ? GAP : 0)
                  pos = center - thick / 2
                } else {
                  from = 0
                  pos = center - groupThick / 2 + k * (thick + GAP)
                }
                const isTip =
                  !stacked ||
                  k === d.values.length - 1 ||
                  d.values.slice(k + 1).every((x) => x === 0)
                const drawn = Math.max(0, size - (stacked && size > GAP ? GAP : 0))
                const d_ = horizontal
                  ? barPath(plotL + from, pos, thick, drawn, 'right')
                  : barPath(pos, plotB - from - drawn, thick, drawn, 'up')
                return (
                  <path
                    key={k}
                    d={d_}
                    fill={SERIES_COLORS[k % SERIES_COLORS.length]}
                    style={isTip ? undefined : {}}
                  />
                )
              })}
              {names.length === 1 && (
                <text
                  className="chart-value-text"
                  textAnchor={horizontal ? 'start' : 'middle'}
                  x={horizontal ? plotL + len(total) + 6 : center}
                  y={horizontal ? center + 4 : plotB - len(total) - 6}
                >
                  {formatChartValue(total, format)}
                </text>
              )}
              {horizontal ? (
                <text className="chart-axis-text" x={plotL - 8} y={center + 4} textAnchor="end">
                  {d.label.length > 24 ? `${d.label.slice(0, 23)}…` : d.label}
                </text>
              ) : (
                (data.length <= 12 || i % Math.ceil(data.length / 12) === 0) && (
                  <text className="chart-axis-text" x={center} y={H - 8} textAnchor="middle">
                    {d.label}
                  </text>
                )
              )}
              <rect
                className="chart-hit"
                x={horizontal ? plotL : center - band / 2}
                y={horizontal ? center - band / 2 : plotT}
                width={horizontal ? plotR - plotL : band}
                height={horizontal ? band : plotB - plotT}
              >
                <title>{tip}</title>
              </rect>
            </g>
          )
        })}
        <line
          className="chart-grid"
          x1={plotL}
          x2={horizontal ? plotL : plotR}
          y1={horizontal ? plotT : plotB}
          y2={plotB}
        />
      </svg>
    </ChartFrame>
  )
}
