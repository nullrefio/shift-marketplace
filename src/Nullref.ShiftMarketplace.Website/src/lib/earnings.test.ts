import { describe, expect, it } from 'vitest'
import type { EarningLine } from './api'
import { advanceable, advanceProblem, quote, stageNote } from './earnings'

const line = (id: string, limit: number, canAdvance = true): EarningLine =>
  ({ bookingId: id, advanceLimit: limit, canAdvance }) as EarningLine

describe('earnings', () => {
  it('only offers shifts that can be advanced', () => {
    expect(advanceable([line('a', 10), line('b', 20, false)]).map((l) => l.bookingId)).toEqual([
      'a',
    ])
  })

  it('quotes the amount, the fee and what lands on the card', () => {
    const q = quote(
      [line('a', 100.1), line('b', 50.2), line('c', 80, false)],
      new Set(['a', 'b', 'c']),
      2.99,
    )
    expect(q).toEqual({ amount: 150.3, fee: 2.99, net: 147.31 })
  })

  it('charges no fee when nothing is chosen', () => {
    expect(quote([line('a', 40)], new Set(), 2.99)).toEqual({ amount: 0, fee: 0, net: 0 })
  })

  it('explains why a request is not possible', () => {
    expect(advanceProblem({ amount: 0, fee: 0, net: 0 }, 10)).toBe('Choose at least one shift.')
    expect(advanceProblem({ amount: 8, fee: 2.99, net: 5.01 }, 10)).toBe(
      'Instant pay starts at $10.',
    )
    expect(advanceProblem({ amount: 40, fee: 2.99, net: 37.01 }, 10)).toBeNull()
  })

  it('describes each stage in words', () => {
    expect(stageNote('Worked')).toMatch(/sign off/)
    expect(stageNote('Nope')).toBe('')
  })
})
