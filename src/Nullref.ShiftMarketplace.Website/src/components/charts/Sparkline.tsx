/** A word-sized trend line for a KPI tile: 2px line, end dot with a surface ring, no axes. The `summary` is its label. */
export function Sparkline({
  values,
  summary,
  width = 96,
  height = 28,
}: {
  values: number[]
  summary: string
  width?: number
  height?: number
}) {
  if (values.length < 2) return null
  const min = Math.min(...values)
  const max = Math.max(...values)
  const span = max - min || 1
  const pad = 5
  const pts = values.map(
    (v, i) =>
      [
        pad + (i / (values.length - 1)) * (width - 2 * pad),
        pad + (1 - (v - min) / span) * (height - 2 * pad),
      ] as const,
  )
  const [lx, ly] = pts[pts.length - 1]
  return (
    <svg
      className="sparkline"
      role="img"
      aria-label={summary}
      viewBox={`0 0 ${width} ${height}`}
      width={width}
      height={height}
      focusable="false"
    >
      <path
        d={pts.map(([px, py], i) => `${i ? 'L' : 'M'}${px.toFixed(1)} ${py.toFixed(1)}`).join('')}
        fill="none"
        stroke="var(--chart-1)"
        strokeWidth={2}
        strokeLinejoin="round"
        strokeLinecap="round"
      />
      <circle
        cx={lx}
        cy={ly}
        r={4}
        fill="var(--chart-1)"
        stroke="var(--color-surface)"
        strokeWidth={2}
      />
    </svg>
  )
}
