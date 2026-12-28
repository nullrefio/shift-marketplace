import type { AgencyForecastWeek, ForecastRow, ForecastWeek, ShiftType, UnitType } from './api'
import { humanize } from './format'

/** The usual hours of each kind of shift, for pre-filling the weekly grid. A night shift ends the next morning. */
export const SHIFT_HOURS: Record<string, [string, string]> = {
  Day: ['07:00', '19:00'],
  Evening: ['15:00', '23:00'],
  Night: ['19:00', '07:00'],
}

const UNIT_TYPE_LABELS: Record<string, string> = {
  MedSurg: 'Med-Surg',
  Icu: 'ICU',
  Er: 'ER',
  Nicu: 'NICU',
  LaborAndDelivery: 'Labor and delivery',
  OrPacu: 'OR / PACU',
}

/** A unit type in words: `Icu` is "ICU", never the code. */
export function unitTypeLabel(unitType: string): string {
  return UNIT_TYPE_LABELS[unitType] ?? humanize(unitType)
}

const SHIFT_ORDER: ShiftType[] = ['Day', 'Evening', 'Night']

export type ForecastGroup = {
  unitType: UnitType
  shiftType: ShiftType
  rows: ForecastRow[]
  total: number
}

/** A week's rows grouped by unit type and shift type, units alphabetical and days, evenings, nights in that order. */
export function groupWeek(week: ForecastWeek): ForecastGroup[] {
  const groups = new Map<string, ForecastGroup>()
  for (const row of week.rows) {
    const key = `${row.unitType}|${row.shiftType}`
    const group = groups.get(key) ?? {
      unitType: row.unitType,
      shiftType: row.shiftType,
      rows: [],
      total: 0,
    }
    group.rows.push(row)
    group.total += row.expected
    groups.set(key, group)
  }
  return [...groups.values()].sort(
    (a, b) =>
      a.unitType.localeCompare(b.unitType) ||
      SHIFT_ORDER.indexOf(a.shiftType) - SHIFT_ORDER.indexOf(b.shiftType),
  )
}

/** Positions to post on each day: the middle of what is expected on the days that need one, at least one. */
export function positionsFor(group: ForecastGroup): number {
  const sorted = group.rows
    .map((r) => Math.round(r.expected))
    .filter((n) => n >= 1)
    .sort((a, b) => a - b)
  if (sorted.length === 0) return 1
  return sorted[Math.floor((sorted.length - 1) / 2)]
}

/** The posting page with this group's days, hours and headcount filled in. Nothing is posted until the manager does it. */
export function postFromForecast(group: ForecastGroup): string {
  const days = group.rows.filter((r) => Math.round(r.expected) >= 1).map((r) => r.date)
  const [from, to] = SHIFT_HOURS[group.shiftType] ?? SHIFT_HOURS.Day
  const params = new URLSearchParams({
    unitType: group.unitType,
    days: days.join(','),
    from,
    to,
    positions: String(positionsFor(group)),
  })
  return `/post?${params.toString()}`
}

/** `2 (1 to 3)` for a day's expected shifts and the likely range. */
export function describeExpected(row: Pick<ForecastRow, 'expected' | 'low' | 'high'>): string {
  const expected = Number.isInteger(row.expected) ? String(row.expected) : row.expected.toFixed(1)
  return row.low === row.high ? expected : `${expected} (${row.low} to ${row.high})`
}

const DISCIPLINE_SHORT: Record<string, string> = {
  RegisteredNurse: 'RN',
  LicensedPracticalNurse: 'LPN',
  RespiratoryTherapist: 'RT',
  PhysicalTherapist: 'PT',
}

/** "14 night RN shifts" for the biggest gap in a week, or null when the pool is expected to cope. */
export function shortfallHeadline(week: AgencyForecastWeek): string | null {
  const top = week.rows[0]
  if (!top || top.shortfall <= 0) return null
  const discipline = DISCIPLINE_SHORT[top.discipline] ?? humanize(top.discipline)
  return `${top.shortfall} ${top.shiftType.toLowerCase()} ${discipline} ${top.shortfall === 1 ? 'shift' : 'shifts'}`
}
