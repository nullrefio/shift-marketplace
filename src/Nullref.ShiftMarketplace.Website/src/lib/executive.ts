import type { FillRateRow, IncentiveEffectReport, UnmetDemandReport } from './api'
import { formatChartValue } from '../components/charts'
import { humanize } from './format'

/** Change against the previous period as a percent of it, or null when there is nothing to compare with. */
export function changePercent(now: number | null | undefined, before: number | null | undefined) {
  if (now == null || before == null || before === 0) return null
  return Math.round((1000 * (now - before)) / Math.abs(before)) / 10
}

export const SHIFT_TYPES = ['Day', 'Evening', 'Night'] as const
export const WEEKDAYS = [
  'Monday',
  'Tuesday',
  'Wednesday',
  'Thursday',
  'Friday',
  'Saturday',
  'Sunday',
] as const

/** Unfilled shifts by shift type (rows) and day of week (columns), summed over unit types. */
export function demandGrid(report: UnmetDemandReport): number[][] {
  return SHIFT_TYPES.map((type) =>
    WEEKDAYS.map((day) =>
      report.cells
        .filter((c) => c.shiftType === type && c.dayOfWeek === day)
        .reduce((n, c) => n + c.unfilled, 0),
    ),
  )
}

/** "Night shifts on Saturdays: 14 unfilled, $9.2K missed" for the three biggest cells. */
export function topDemandCells(report: UnmetDemandReport, count = 3): string[] {
  const merged = new Map<string, { type: string; day: string; unfilled: number; missed: number }>()
  for (const c of report.cells) {
    const key = `${c.shiftType}|${c.dayOfWeek}`
    const cur = merged.get(key) ?? { type: c.shiftType, day: c.dayOfWeek, unfilled: 0, missed: 0 }
    cur.unfilled += c.unfilled
    cur.missed += c.missedRevenue
    merged.set(key, cur)
  }
  return [...merged.values()]
    .filter((c) => c.unfilled > 0)
    .sort((a, b) => b.unfilled - a.unfilled || b.missed - a.missed)
    .slice(0, count)
    .map(
      (c) =>
        `${humanize(c.type)} shifts on ${c.day}s: ${c.unfilled} unfilled, ${formatChartValue(c.missed, 'currency')} missed`,
    )
}

export interface IncentiveSummary {
  withPercent: number | null
  withoutPercent: number | null
  hoursFaster: number | null
}

/**
 * Fill rate with and without an incentive across every lead-time bucket, and how much sooner incentive shifts filled (the
 * average of the buckets' median hours, weighted by filled shifts, where both arms have data).
 */
export function summariseIncentive(report: IncentiveEffectReport): IncentiveSummary {
  let wShifts = 0,
    wFilled = 0,
    oShifts = 0,
    oFilled = 0
  let gap = 0,
    weight = 0
  for (const r of report.overall) {
    wShifts += r.withIncentive.shifts
    wFilled += r.withIncentive.filled
    oShifts += r.withoutIncentive.shifts
    oFilled += r.withoutIncentive.filled
    const a = r.withIncentive.medianHoursToFill
    const b = r.withoutIncentive.medianHoursToFill
    if (a != null && b != null) {
      const w = r.withIncentive.filled
      gap += (b - a) * w
      weight += w
    }
  }
  const pct = (n: number, d: number) => (d === 0 ? null : Math.round((1000 * n) / d) / 10)
  return {
    withPercent: pct(wFilled, wShifts),
    withoutPercent: pct(oFilled, oShifts),
    hoursFaster: weight === 0 ? null : Math.round((10 * gap) / weight) / 10,
  }
}

/** Fill rate over every row of a grouped report, by the same rule as the API: filled over filled plus unfilled. */
export function overallFillRate(rows: FillRateRow[]): number | null {
  const filled = rows.reduce((n, r) => n + r.filled, 0)
  const unfilled = rows.reduce((n, r) => n + r.unfilled, 0)
  return filled + unfilled === 0 ? null : Math.round((1000 * filled) / (filled + unfilled)) / 10
}
