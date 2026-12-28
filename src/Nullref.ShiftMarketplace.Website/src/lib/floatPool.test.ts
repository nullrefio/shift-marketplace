import { describe, expect, it } from 'vitest'
import { describeUnits, describeWait } from './floatPool'

describe('float pool wording', () => {
  it('names the units, or all of them', () => {
    expect(describeUnits({ homeUnitNames: ['ICU', 'ER'] })).toBe('ICU, ER')
    expect(describeUnits({ homeUnitNames: [] })).toBe('All units')
  })
  it('says how long the pool has the shift to itself', () => {
    expect(describeWait(0)).toBe('at once')
    expect(describeWait(30)).toBe('after 30 minutes')
    expect(describeWait(60)).toBe('after 1 hour')
    expect(describeWait(90)).toBe('after 1.5 hours')
    expect(describeWait(120)).toBe('after 2 hours')
  })
})
