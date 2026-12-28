import { describe, expect, it } from 'vitest'
import { changePercent, demandGrid, summariseIncentive, topDemandCells } from './executive'
import { periodRange, previousRange, trendRange } from './periods'
import type { IncentiveEffectReport, UnmetDemandReport } from './api'

const cell = (
  shiftType: 'Day' | 'Night',
  dayOfWeek: 'Saturday' | 'Monday',
  unfilled: number,
  missedRevenue: number,
) =>
  ({
    unitType: 'Icu',
    shiftType,
    dayOfWeek,
    unfilled,
    missedRevenue,
  }) as UnmetDemandReport['cells'][number]

describe('periods', () => {
  it('this month runs from the 1st to today', () => {
    expect(periodRange('this-month', '2026-10-27')).toEqual({
      from: '2026-10-01',
      to: '2026-10-27',
    })
  })
  it('last month is the whole calendar month', () => {
    expect(periodRange('last-month', '2026-10-27')).toEqual({
      from: '2026-09-01',
      to: '2026-09-30',
    })
    expect(periodRange('last-month', '2026-01-05')).toEqual({
      from: '2025-12-01',
      to: '2025-12-31',
    })
  })
  it('the quarter starts on the first of its first month', () => {
    expect(periodRange('quarter', '2026-11-15').from).toBe('2026-10-01')
    expect(periodRange('quarter', '2026-02-10').from).toBe('2026-01-01')
  })
  it('six months starts five months back', () => {
    expect(periodRange('six-months', '2026-10-27').from).toBe('2026-05-01')
  })
  it('the previous period is the same length straight before', () => {
    expect(previousRange({ from: '2026-10-01', to: '2026-10-27' })).toEqual({
      from: '2026-09-04',
      to: '2026-09-30',
    })
  })
  it('the trend always covers six months', () => {
    expect(trendRange({ from: '2026-10-01', to: '2026-10-27' }).from).toBe('2026-05-01')
  })
})

describe('executive helpers', () => {
  it('change is a percent of the previous value, null without one', () => {
    expect(changePercent(110, 100)).toBe(10)
    expect(changePercent(90, 100)).toBe(-10)
    expect(changePercent(5, 0)).toBeNull()
    expect(changePercent(5, null)).toBeNull()
  })
  it('sums unmet demand into a shift type by day grid', () => {
    const grid = demandGrid({
      cells: [
        cell('Day', 'Monday', 2, 100),
        cell('Day', 'Monday', 3, 100),
        cell('Night', 'Saturday', 4, 900),
      ],
      totalUnfilled: 9,
      totalMissedRevenue: 1100,
    })
    expect(grid[0][0]).toBe(5)
    expect(grid[2][5]).toBe(4)
  })
  it('writes out the biggest cells', () => {
    const lines = topDemandCells({
      cells: [cell('Day', 'Monday', 2, 100), cell('Night', 'Saturday', 14, 9200)],
      totalUnfilled: 16,
      totalMissedRevenue: 9300,
    })
    expect(lines[0]).toBe('Night shifts on Saturdays: 14 unfilled, $9.2K missed')
    expect(lines).toHaveLength(2)
  })
  it('summarises the incentive effect across lead-time buckets', () => {
    const arm = (shifts: number, filled: number, h: number) => ({
      shifts,
      filled,
      fillRatePercent: null,
      medianHoursToFill: h,
    })
    const report = {
      rows: [],
      overall: [
        {
          key: 'All',
          label: 'All',
          leadTime: 'UnderOneDay',
          withIncentive: arm(10, 9, 4),
          withoutIncentive: arm(10, 6, 10),
        },
        {
          key: 'All',
          label: 'All',
          leadTime: 'OverSevenDays',
          withIncentive: arm(10, 9, 20),
          withoutIncentive: arm(30, 24, 26),
        },
      ],
    } as unknown as IncentiveEffectReport
    expect(summariseIncentive(report)).toEqual({
      withPercent: 90,
      withoutPercent: 75,
      hoursFaster: 6,
    })
  })
})
