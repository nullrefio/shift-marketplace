/**
 * Formatting for the values the API sends. Dates are ISO calendar dates (`2026-10-05`) and local date-times have no
 * offset (`2026-10-05T08:00:00`): they are the facility's wall-clock time, so they are never converted through the
 * browser's own zone. The zone is shown beside them instead (`zoneAbbreviation`).
 */
import type { Discipline } from './api'

const MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
const DAYS = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat']

function parseDate(iso: string): { y: number; m: number; d: number } {
  const [y, m, d] = iso.slice(0, 10).split('-').map(Number)
  return { y, m, d }
}

/** Day of week (0 = Sunday) of a calendar date, independent of the browser's zone. */
function dayOfWeek(iso: string): number {
  const { y, m, d } = parseDate(iso)
  return new Date(Date.UTC(y, m - 1, d)).getUTCDay()
}

/** `Mon Oct 5` */
export function formatDay(iso: string): string {
  const { m, d } = parseDate(iso)
  return `${DAYS[dayOfWeek(iso)]} ${MONTHS[m - 1]} ${d}`
}

/** `Oct 5, 2026` */
export function formatDate(iso: string | null | undefined): string {
  if (!iso) return '-'
  const { y, m, d } = parseDate(iso)
  return `${MONTHS[m - 1]} ${d}, ${y}`
}

/** `Oct 5 - Oct 11, 2026` */
export function formatWeek(weekStart: string, weekEnd: string): string {
  const a = parseDate(weekStart)
  const b = parseDate(weekEnd)
  const left = `${MONTHS[a.m - 1]} ${a.d}${a.y === b.y ? '' : `, ${a.y}`}`
  return `${left} - ${MONTHS[b.m - 1]} ${b.d}, ${b.y}`
}

/** `8:00 AM` from `2026-10-05T08:00:00` */
export function formatTime(local: string): string {
  const [h, m] = local.slice(11, 16).split(':').map(Number)
  const hour = h % 12 === 0 ? 12 : h % 12
  return `${hour}:${String(m).padStart(2, '0')} ${h < 12 ? 'AM' : 'PM'}`
}

/** `Mon Oct 5, 8:00 AM` */
export function formatDateTime(local: string): string {
  return `${formatDay(local)}, ${formatTime(local)}`
}

/** Minutes as `7h 30m`, or `8h`, or `45m`. */
export function formatMinutes(minutes: number): string {
  const sign = minutes < 0 ? '-' : ''
  const abs = Math.abs(minutes)
  const h = Math.floor(abs / 60)
  const m = abs % 60
  if (h === 0) return `${sign}${m}m`
  return m === 0 ? `${sign}${h}h` : `${sign}${h}h ${m}m`
}

/** Minutes as decimal hours to two places, as invoices and payroll show them: `7.50`. */
export function formatHours(minutes: number): string {
  return (minutes / 60).toFixed(2)
}

const usd = new Intl.NumberFormat('en-US', { style: 'currency', currency: 'USD' })

export function formatMoney(amount: number | null | undefined): string {
  return amount === null || amount === undefined ? '-' : usd.format(amount)
}

/** `CDT`, `PST`, `MST` for the facility's zone on the given date (daylight time changes the answer). */
export function zoneAbbreviation(timeZoneId: string, isoDate: string): string {
  const { y, m, d } = parseDate(isoDate)
  try {
    const parts = new Intl.DateTimeFormat('en-US', {
      timeZone: timeZoneId,
      timeZoneName: 'short',
    }).formatToParts(new Date(Date.UTC(y, m - 1, d, 12)))
    return parts.find((p) => p.type === 'timeZoneName')?.value ?? timeZoneId
  } catch {
    return timeZoneId
  }
}

/** The API's local date-time text for a `datetime-local` input value (`2026-10-05T08:00` -> `2026-10-05T08:00:00`). */
export function toApiLocal(inputValue: string): string {
  return inputValue.length === 16 ? `${inputValue}:00` : inputValue
}

/** The other direction: the API's text for a `datetime-local` input. */
export function toInputLocal(apiValue: string): string {
  return apiValue.slice(0, 16)
}

/** Today's calendar date in the browser, `2026-10-24`. */
export function todayIso(now: Date = new Date()): string {
  const p = (n: number) => String(n).padStart(2, '0')
  return `${now.getFullYear()}-${p(now.getMonth() + 1)}-${p(now.getDate())}`
}

/** Adds days to an ISO calendar date. */
export function addDays(iso: string, days: number): string {
  const { y, m, d } = parseDate(iso)
  const t = new Date(Date.UTC(y, m - 1, d + days))
  const p = (n: number) => String(n).padStart(2, '0')
  return `${t.getUTCFullYear()}-${p(t.getUTCMonth() + 1)}-${p(t.getUTCDate())}`
}

/** True when `iso` falls in `[start, end]`, comparing calendar dates as text (valid for ISO dates). */
export function isWithin(iso: string, start: string, end: string): boolean {
  return iso >= start && iso <= end
}

/** `OnCall` -> `On call`, `DoubleTime` -> `Double time`: enum names for people. */
export function humanize(enumName: string): string {
  const spaced = enumName.replace(/([a-z0-9])([A-Z])/g, '$1 $2').toLowerCase()
  return spaced.charAt(0).toUpperCase() + spaced.slice(1)
}

/** Total of a list of numbers without floating-point drift: sums in cents. */
export function sumMoney(values: readonly number[]): number {
  return values.reduce((cents, v) => cents + Math.round(v * 100), 0) / 100
}

/** The disciplines a shift can be posted for, in display order. */
export const DISCIPLINES: Discipline[] = [
  'RegisteredNurse',
  'LicensedPracticalNurse',
  'RespiratoryTherapist',
  'PhysicalTherapist',
]

/**
 * Parses a timestamp from the API. Instants arrive as UTC, usually with a trailing `Z`; one without any offset is still UTC,
 * so `Z` is added rather than letting `Date` read it as the browser's own zone.
 */
export function parseUtc(utc: string): Date {
  const hasOffset = /(Z|[+-]\d{2}:?\d{2})$/i.test(utc)
  return new Date(hasOffset ? utc : `${utc}Z`)
}

function clockText(d: Date): string {
  const h = d.getHours()
  return `${h % 12 === 0 ? 12 : h % 12}:${String(d.getMinutes()).padStart(2, '0')} ${h < 12 ? 'AM' : 'PM'}`
}

/** `Oct 25, 2026` in the browser's zone, from an API UTC timestamp. */
export function formatLocalDate(utc: string | null | undefined): string {
  if (!utc) return '-'
  const d = parseUtc(utc)
  return `${MONTHS[d.getMonth()]} ${d.getDate()}, ${d.getFullYear()}`
}

/** `9:05 AM` in the browser's zone, from an API UTC timestamp. */
export function formatLocalTime(utc: string): string {
  return clockText(parseUtc(utc))
}

/**
 * `Oct 25, 9:05 AM` in the browser's zone, from an API UTC timestamp (the year is added when it is not this year).
 * The zone is never shown: a time on screen is the viewer's own time.
 */
export function formatLocal(utc: string, now: Date = new Date()): string {
  const d = parseUtc(utc)
  const year = d.getFullYear() === now.getFullYear() ? '' : `, ${d.getFullYear()}`
  return `${MONTHS[d.getMonth()]} ${d.getDate()}${year}, ${clockText(d)}`
}

const CHANNEL_LABELS: Record<string, string> = {
  Sms: 'Text message',
  InApp: 'In app',
  Log: 'Log only',
}

/** A notification channel in words: `Sms` is "Text message", never the code. */
export function channelLabel(channel: string): string {
  return CHANNEL_LABELS[channel] ?? humanize(channel)
}

/** "(212) 555-0124" for a US number in "+12125550124" form; any other number is shown as it was saved. */
export function formatPhone(phone: string | null | undefined): string {
  const match = /^\+1(\d{3})(\d{3})(\d{4})$/.exec(phone ?? '')
  return match ? `(${match[1]}) ${match[2]}-${match[3]}` : (phone ?? '')
}
