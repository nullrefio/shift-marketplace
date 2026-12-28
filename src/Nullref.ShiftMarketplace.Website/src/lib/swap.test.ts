import { describe, expect, it } from 'vitest'
import { isLive, offerStatusText, takeConsequence, takenStatusText } from './swap'

describe('swap wording', () => {
  it('says the shift is still yours while a swap is open or waiting', () => {
    expect(offerStatusText({ status: 'Open', takenBy: null, needsApproval: false })).toMatch(
      /stays yours/,
    )
    expect(
      offerStatusText({ status: 'PendingApproval', takenBy: 'Dana Taker', needsApproval: true }),
    ).toMatch(/Dana Taker took it.*still yours/)
  })

  it('says who has the shift once it is swapped', () => {
    expect(
      offerStatusText({ status: 'Completed', takenBy: 'Dana Taker', needsApproval: false }),
    ).toBe('Dana Taker has the shift.')
    expect(
      takenStatusText({ status: 'Completed', offeredBy: 'Casey Nurse', needsApproval: false }),
    ).toMatch(/Yours, taken over from Casey Nurse/)
  })

  it('explains approval before a clinician takes a shift', () => {
    expect(takeConsequence(true)).toMatch(/approve/)
    expect(takeConsequence(false)).toMatch(/straight away/)
  })

  it('knows which swaps are still in play', () => {
    expect(isLive({ status: 'Open' })).toBe(true)
    expect(isLive({ status: 'PendingApproval' })).toBe(true)
    expect(isLive({ status: 'Completed' })).toBe(false)
    expect(isLive({ status: 'Cancelled' })).toBe(false)
  })
})
