import { describe, expect, it } from 'vitest'
import { currentMonthInput, listDisciplines, monthStart, savingsSentence } from './value'
import { formatMoney } from './format'
import type { SavingsPeriod } from './api'

const period = (over: Partial<SavingsPeriod>): SavingsPeriod => ({
  period: 'Month',
  from: '2026-10-01',
  to: '2026-10-27',
  billedHours: 100,
  floatPoolHours: 0,
  spend: 5000,
  baselineCost: 6000,
  savings: 1000,
  shiftsWithoutBaseline: 0,
  ...over,
})

describe('value helpers', () => {
  it('lists disciplines for people', () => {
    expect(listDisciplines([])).toBe('')
    expect(listDisciplines(['RegisteredNurse'])).toBe('Registered nurse')
    expect(listDisciplines(['RegisteredNurse', 'RespiratoryTherapist'])).toBe(
      'Registered nurse and Respiratory therapist',
    )
    expect(
      listDisciplines(['RegisteredNurse', 'LicensedPracticalNurse', 'PhysicalTherapist']),
    ).toBe('Registered nurse, Licensed practical nurse and Physical therapist')
  })
  it('says what was saved against the baseline, or that it cost more', () => {
    expect(savingsSentence(period({}), formatMoney)).toBe(
      '$1,000.00 less than the baseline of $6,000.00 for the same hours',
    )
    expect(savingsSentence(period({ savings: -250 }), formatMoney)).toBe(
      '$250.00 more than the baseline of $6,000.00 for the same hours',
    )
    expect(savingsSentence(period({ savings: null, baselineCost: null }), formatMoney)).toBeNull()
  })
  it('turns a month input into the first of the month', () => {
    expect(monthStart('2026-10')).toBe('2026-10-01')
    expect(currentMonthInput('2026-10-27')).toBe('2026-10')
  })
})
