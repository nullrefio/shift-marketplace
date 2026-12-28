import type { ReactNode } from 'react'
import { formatChartValue, type ChartFormat } from './chartFormat'

export const SERIES_COLORS = [
  'var(--chart-1)',
  'var(--chart-2)',
  'var(--chart-3)',
  'var(--chart-4)',
]

/** A chart's title-less wrapper: the `summary` is the aria-label, and the numbers are also in a table only screen readers see. */
export function ChartFrame({
  summary,
  legend,
  table,
  children,
}: {
  summary: string
  legend?: string[]
  table: ReactNode
  children: ReactNode
}) {
  return (
    <figure className="chart" role="img" aria-label={summary}>
      {legend && legend.length > 1 && (
        <ul className="chart-legend" aria-hidden="true">
          {legend.map((name, i) => (
            <li key={name}>
              <span
                className="chart-key"
                style={{ background: SERIES_COLORS[i % SERIES_COLORS.length] }}
              />
              {name}
            </li>
          ))}
        </ul>
      )}
      <div aria-hidden="true">{children}</div>
      <div className="sr-only">{table}</div>
    </figure>
  )
}

/** The hidden table: one row per label, one column per series. */
export function DataTable({
  labels,
  names,
  rows,
  format,
}: {
  labels: string[]
  names: string[]
  rows: (number | null)[][]
  format: ChartFormat
}) {
  return (
    <table>
      <caption>Chart data</caption>
      <thead>
        <tr>
          <th scope="col">Label</th>
          {names.map((n) => (
            <th scope="col" key={n}>
              {n}
            </th>
          ))}
        </tr>
      </thead>
      <tbody>
        {labels.map((label, r) => (
          <tr key={`${label}-${r}`}>
            <th scope="row">{label}</th>
            {rows[r].map((v, c) => (
              <td key={c}>{v === null ? '-' : formatChartValue(v, format)}</td>
            ))}
          </tr>
        ))}
      </tbody>
    </table>
  )
}
