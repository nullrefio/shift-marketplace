/** Number formats shared by the charts: the same value reads the same on an axis, in a tooltip and in the hidden table. */
export type ChartFormat = 'currency' | 'percent' | 'hours' | 'count'

function compact(n: number): string {
  const abs = Math.abs(n)
  if (abs >= 1_000_000) return `${trim(n / 1_000_000)}M`
  if (abs >= 1_000) return `${trim(n / 1_000)}K`
  return trim(n)
}

function trim(n: number): string {
  return String(Math.round(n * 10) / 10)
}

/** Compact from 1,000 up: `$1.2K`, `$2.4M`, `29.6%`, `8h`, `3 days`, `1.2K`. */
export function formatChartValue(value: number, format: ChartFormat): string {
  switch (format) {
    case 'currency':
      return `${value < 0 ? '-' : ''}$${compact(Math.abs(value))}`
    case 'percent':
      return `${trim(value)}%`
    case 'hours':
      return Math.abs(value) >= 48 ? `${trim(value / 24)} days` : `${trim(value)}h`
    default:
      return compact(value)
  }
}

/** Round axis ticks from 0 to just above `max`: 0 / 25 / 50 / 75 / 100. */
export function niceTicks(max: number, count = 4): number[] {
  if (!(max > 0)) return [0, 1]
  const rough = max / count
  const power = 10 ** Math.floor(Math.log10(rough))
  const step = [1, 2, 2.5, 5, 10].map((m) => m * power).find((s) => s >= rough) ?? power * 10
  const ticks: number[] = []
  for (let t = 0; t < max + step; t += step) {
    ticks.push(Math.round(t * 1000) / 1000)
    if (t >= max) break
  }
  return ticks
}
