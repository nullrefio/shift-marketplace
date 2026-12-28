import { describe, expect, it } from 'vitest'
import {
  describeExpected,
  groupWeek,
  positionsFor,
  postFromForecast,
  shortfallHeadline,
} from './forecast'
import type { AgencyForecastWeek, ForecastRow, ForecastWeek } from './api'

const row = (patch: Partial<ForecastRow>): ForecastRow => ({
  unitType: 'Icu',
  shiftType: 'Day',
  date: '2026-10-19',
  dayOfWeek: 'Monday',
  expected: 2,
  low: 1,
  high: 3,
  ...patch,
})

const week = (rows: ForecastRow[]): ForecastWeek => ({
  weekStart: '2026-10-19',
  expectedShifts: rows.reduce((s, r) => s + r.expected, 0),
  rows,
})

describe('forecast helpers', () => {
  it('groups a week by unit type and shift type, in a steady order', () => {
    const groups = groupWeek(
      week([
        row({ unitType: 'MedSurg', shiftType: 'Night' }),
        row({ unitType: 'Icu', shiftType: 'Night', date: '2026-10-20' }),
        row({ unitType: 'Icu', shiftType: 'Day' }),
        row({ unitType: 'Icu', shiftType: 'Day', date: '2026-10-21', expected: 3 }),
      ]),
    )
    expect(groups.map((g) => `${g.unitType} ${g.shiftType}`)).toEqual([
      'Icu Day',
      'Icu Night',
      'MedSurg Night',
    ])
    expect(groups[0].rows).toHaveLength(2)
    expect(groups[0].total).toBe(5)
  })

  it('posts the middle headcount, on the days that need at least one', () => {
    const group = groupWeek(
      week([
        row({ expected: 1 }),
        row({ date: '2026-10-20', expected: 4 }),
        row({ date: '2026-10-21', expected: 2 }),
        row({ date: '2026-10-22', expected: 0.3 }),
      ]),
    )[0]
    expect(positionsFor(group)).toBe(2)
    const link = new URL(postFromForecast(group), 'http://x')
    expect(link.pathname).toBe('/post')
    expect(link.searchParams.get('days')).toBe('2026-10-19,2026-10-20,2026-10-21')
    expect(link.searchParams.get('unitType')).toBe('Icu')
    expect(link.searchParams.get('from')).toBe('07:00')
    expect(link.searchParams.get('to')).toBe('19:00')
    expect(link.searchParams.get('positions')).toBe('2')
  })

  it('uses night hours that run into the morning', () => {
    const group = groupWeek(week([row({ shiftType: 'Night' })]))[0]
    const link = new URL(postFromForecast(group), 'http://x')
    expect(link.searchParams.get('from')).toBe('19:00')
    expect(link.searchParams.get('to')).toBe('07:00')
  })

  it('writes the expectation with its range', () => {
    expect(describeExpected({ expected: 2, low: 1, high: 3 })).toBe('2 (1 to 3)')
    expect(describeExpected({ expected: 1.5, low: 1, high: 2 })).toBe('1.5 (1 to 2)')
    expect(describeExpected({ expected: 3, low: 3, high: 3 })).toBe('3')
  })

  it('names the biggest gap in a week, or nothing when there is none', () => {
    const gap: AgencyForecastWeek = {
      weekStart: '2026-11-02',
      shortfall: 15,
      rows: [
        {
          discipline: 'RegisteredNurse',
          shiftType: 'Night',
          expected: 30,
          low: 20,
          high: 35,
          capacity: 16,
          shortfall: 14,
        },
        {
          discipline: 'RespiratoryTherapist',
          shiftType: 'Day',
          expected: 5,
          low: 4,
          high: 6,
          capacity: 4,
          shortfall: 1,
        },
      ],
    }
    expect(shortfallHeadline(gap)).toBe('14 night RN shifts')
    expect(shortfallHeadline({ ...gap, rows: [{ ...gap.rows[0], shortfall: 0 }] })).toBeNull()
    expect(shortfallHeadline({ ...gap, rows: [] })).toBeNull()
  })
})
