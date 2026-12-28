import { describe, expect, it } from 'vitest'
import { isMonth, lastFullMonth, monthBounds, thisMonth } from './reviewMonth'

describe('reviewMonth', () => {
  it('opens on the last full month, across a year boundary', () => {
    expect(lastFullMonth('2026-10-27')).toBe('2026-09')
    expect(lastFullMonth('2026-01-03')).toBe('2025-12')
    expect(thisMonth('2026-10-27')).toBe('2026-10')
  })

  it('knows the first and last day of a month, leap years included', () => {
    expect(monthBounds('2026-09')).toEqual({ from: '2026-09-01', to: '2026-09-30' })
    expect(monthBounds('2028-02')).toEqual({ from: '2028-02-01', to: '2028-02-29' })
  })

  it('accepts only yyyy-MM', () => {
    expect(isMonth('2026-09')).toBe(true)
    expect(isMonth('2026-13')).toBe(false)
    expect(isMonth('2026-9')).toBe(false)
    expect(isMonth(undefined)).toBe(false)
  })
})
