import { BarChart } from './BarChart'
import type { ChartFormat } from './chartFormat'

/** A distribution: touching columns (2px surface gap) of counts per bucket, one series, labels under each column. */
export function Histogram({
  buckets,
  name = 'Shifts',
  format = 'count',
  summary,
}: {
  buckets: { label: string; count: number }[]
  name?: string
  format?: ChartFormat
  summary: string
}) {
  return (
    <BarChart
      data={buckets.map((b) => ({ label: b.label, values: [b.count] }))}
      names={[name]}
      format={format}
      summary={summary}
    />
  )
}
