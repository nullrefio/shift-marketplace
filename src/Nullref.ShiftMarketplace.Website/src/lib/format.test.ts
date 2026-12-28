import { afterEach, describe, expect, it } from 'vitest'
import {
  addDays,
  formatDate,
  formatDay,
  formatDateTime,
  formatHours,
  formatLocal,
  formatLocalDate,
  formatLocalTime,
  formatMinutes,
  formatMoney,
  formatTime,
  formatWeek,
  humanize,
  isWithin,
  parseUtc,
  sumMoney,
  toApiLocal,
  toInputLocal,
  todayIso,
  zoneAbbreviation,
} from './format'

describe('dates and times', () => {
  it('formats a week and keeps the year when it changes', () => {
    expect(formatWeek('2026-10-05', '2026-10-11')).toBe('Oct 5 - Oct 11, 2026')
    expect(formatWeek('2026-12-28', '2027-01-03')).toBe('Dec 28, 2026 - Jan 3, 2027')
  })

  it('formats local date-times as written, without any zone conversion', () => {
    expect(formatTime('2026-10-05T08:00:00')).toBe('8:00 AM')
    expect(formatTime('2026-10-05T00:15:00')).toBe('12:15 AM')
    expect(formatTime('2026-10-05T12:00:00')).toBe('12:00 PM')
    expect(formatTime('2026-10-05T23:45:00')).toBe('11:45 PM')
    expect(formatDateTime('2026-10-05T08:00:00')).toBe('Mon Oct 5, 8:00 AM')
  })

  it('handles missing dates', () => {
    expect(formatDate(null)).toBe('-')
    expect(formatDate('2026-10-05')).toBe('Oct 5, 2026')
  })

  it('names the facility zone and follows daylight time', () => {
    expect(zoneAbbreviation('America/Chicago', '2026-10-05')).toBe('CDT')
    expect(zoneAbbreviation('America/Chicago', '2026-12-01')).toBe('CST')
    expect(zoneAbbreviation('America/Phoenix', '2026-07-01')).toBe('MST')
    expect(zoneAbbreviation('Not/AZone', '2026-07-01')).toBe('Not/AZone')
  })

  it('round-trips datetime-local input values', () => {
    expect(toApiLocal('2026-10-05T08:00')).toBe('2026-10-05T08:00:00')
    expect(toInputLocal('2026-10-05T08:00:00')).toBe('2026-10-05T08:00')
  })

  it('does arithmetic on calendar dates across month and year ends', () => {
    expect(addDays('2026-10-31', 1)).toBe('2026-11-01')
    expect(addDays('2026-01-01', -1)).toBe('2025-12-31')
    expect(isWithin('2026-10-11', '2026-10-05', '2026-10-11')).toBe(true)
    expect(isWithin('2026-10-12', '2026-10-05', '2026-10-11')).toBe(false)
  })
})

describe('time zone independence', () => {
  const original = process.env.TZ
  afterEach(() => {
    process.env.TZ = original
  })

  it('gives the same calendar date for a local midnight in any browser zone', () => {
    for (const tz of ['UTC', 'America/Los_Angeles', 'Pacific/Auckland']) {
      process.env.TZ = tz
      expect(formatDay('2026-10-05')).toBe('Mon Oct 5')
      expect(addDays('2026-03-08', 1)).toBe('2026-03-09')
      expect(todayIso(new Date(2026, 9, 24, 23, 30))).toBe('2026-10-24')
    }
  })
})

describe('API timestamps shown in the browser zone', () => {
  const original = process.env.TZ
  afterEach(() => {
    process.env.TZ = original
  })

  it('converts a UTC instant to the browser zone and never prints the zone', () => {
    process.env.TZ = 'America/Chicago'
    expect(formatLocal('2026-10-25T14:05:00Z', new Date(2026, 9, 28))).toBe('Oct 25, 9:05 AM')
    expect(formatLocalTime('2026-10-25T14:05:00Z')).toBe('9:05 AM')
    expect(formatLocalDate('2026-10-25T03:00:00Z')).toBe('Oct 24, 2026')
    process.env.TZ = 'Asia/Kolkata'
    expect(formatLocal('2026-10-25T14:05:00Z', new Date(2026, 9, 28))).toBe('Oct 25, 7:35 PM')
  })

  it('reads a timestamp with no offset as UTC and adds the year when it is not this year', () => {
    process.env.TZ = 'America/Los_Angeles'
    expect(parseUtc('2026-10-25T14:05:00').toISOString()).toBe('2026-10-25T14:05:00.000Z')
    expect(formatLocal('2025-12-31T23:30:00', new Date(2026, 9, 28))).toBe('Dec 31, 2025, 3:30 PM')
  })

  it('shows a dash for a missing date', () => {
    expect(formatLocalDate(null)).toBe('-')
  })
})

describe('amounts', () => {
  it('formats minutes both ways', () => {
    expect(formatMinutes(450)).toBe('7h 30m')
    expect(formatMinutes(480)).toBe('8h')
    expect(formatMinutes(45)).toBe('45m')
    expect(formatHours(450)).toBe('7.50')
  })

  it('formats money and handles absent values', () => {
    expect(formatMoney(1234.5)).toBe('$1,234.50')
    expect(formatMoney(undefined)).toBe('-')
    expect(formatMoney(-12)).toBe('-$12.00')
  })

  it('sums money without floating point drift', () => {
    expect(sumMoney([0.1, 0.2])).toBe(0.3)
    expect(sumMoney([])).toBe(0)
    expect(sumMoney([19.99, 5.01, 100])).toBe(125)
  })

  it('turns enum names into words', () => {
    expect(humanize('DoubleTime')).toBe('Double time')
    expect(humanize('Regular')).toBe('Regular')
  })
})
