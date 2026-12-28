import { addDays, todayIso } from './format'

export type PeriodKey = 'this-month' | 'last-month' | 'quarter' | 'six-months'

export const PERIODS: { key: PeriodKey; label: string }[] = [
  { key: 'this-month', label: 'This month' },
  { key: 'last-month', label: 'Last month' },
  { key: 'quarter', label: 'This quarter' },
  { key: 'six-months', label: 'Last 6 months' },
]

export interface DateRange {
  from: string
  to: string
}

const monthStart = (iso: string, back = 0): string => {
  const [y, m] = iso.split('-').map(Number)
  const t = new Date(Date.UTC(y, m - 1 - back, 1))
  return `${t.getUTCFullYear()}-${String(t.getUTCMonth() + 1).padStart(2, '0')}-01`
}

const days = (r: DateRange) => Math.round((Date.parse(r.to) - Date.parse(r.from)) / 86_400_000) + 1

/** The dates a period covers, ending today except for last month, which is the whole calendar month. */
export function periodRange(key: PeriodKey, today: string = todayIso()): DateRange {
  switch (key) {
    case 'this-month':
      return { from: monthStart(today), to: today }
    case 'last-month':
      return { from: monthStart(today, 1), to: addDays(monthStart(today), -1) }
    case 'quarter': {
      const m = Number(today.slice(5, 7))
      return { from: monthStart(today, (m - 1) % 3), to: today }
    }
    default:
      return { from: monthStart(today, 5), to: today }
  }
}

/** The stretch of the same length straight before `range`, for "vs previous period". */
export function previousRange(range: DateRange): DateRange {
  const n = days(range)
  return { from: addDays(range.from, -n), to: addDays(range.from, -1) }
}

/** Six calendar months ending with the month of `range.to`, so the monthly trend always has a line to draw. */
export function trendRange(range: DateRange): DateRange {
  return { from: monthStart(range.to, 5), to: range.to }
}
