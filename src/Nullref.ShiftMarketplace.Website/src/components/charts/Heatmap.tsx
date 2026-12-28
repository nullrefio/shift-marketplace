import { ChartFrame, DataTable } from './ChartFrame'
import { formatChartValue, type ChartFormat } from './chartFormat'

/**
 * A grid of cells shaded from light to dark in one hue (rows x columns; the unmet-demand map is 3 shift types x 7 days). The legend shows the
 * range, each cell shows its value when it fits, and the hover title and hidden table carry every value.
 */
export function Heatmap({
  rows,
  columns,
  values,
  format = 'count',
  summary,
}: {
  rows: string[]
  columns: string[]
  values: number[][]
  format?: ChartFormat
  summary: string
}) {
  const max = Math.max(0, ...values.flat())
  const cellW = 62
  const cellH = 34
  const labelW = 84
  const W = labelW + columns.length * cellW
  const H = 22 + rows.length * cellH
  return (
    <ChartFrame
      summary={summary}
      table={<DataTable labels={rows} names={columns} rows={values} format={format} />}
    >
      <svg viewBox={`0 0 ${W} ${H}`} focusable="false">
        {columns.map((c, ci) => (
          <text
            key={c}
            className="chart-axis-text"
            x={labelW + ci * cellW + cellW / 2}
            y={14}
            textAnchor="middle"
          >
            {c}
          </text>
        ))}
        {rows.map((r, ri) => (
          <g key={r}>
            <text
              className="chart-axis-text"
              x={labelW - 8}
              y={22 + ri * cellH + cellH / 2 + 4}
              textAnchor="end"
            >
              {r}
            </text>
            {columns.map((c, ci) => {
              const v = values[ri]?.[ci] ?? 0
              const t = max === 0 ? 0 : v / max
              return (
                <g key={c}>
                  <rect
                    x={labelW + ci * cellW + 1}
                    y={22 + ri * cellH + 1}
                    width={cellW - 2}
                    height={cellH - 2}
                    rx={4}
                    fill={`color-mix(in srgb, var(--chart-1) ${Math.round(8 + t * 92)}%, var(--color-surface))`}
                  >
                    <title>{`${r}, ${c}: ${formatChartValue(v, format)}`}</title>
                  </rect>
                  {v > 0 && (
                    <text
                      x={labelW + ci * cellW + cellW / 2}
                      y={22 + ri * cellH + cellH / 2 + 4}
                      textAnchor="middle"
                      className="chart-value-text"
                      style={{ fill: t > 0.55 ? 'var(--color-primary-text)' : undefined }}
                    >
                      {formatChartValue(v, format)}
                    </text>
                  )}
                </g>
              )
            })}
          </g>
        ))}
      </svg>
      <div className="chart-heat-legend">
        <span>0</span>
        <span className="chart-ramp" />
        <span>{formatChartValue(max, format)}</span>
      </div>
    </ChartFrame>
  )
}
