import { describe, expect, it } from 'vitest'
import { describeTiming, toDraft, toSave } from './escalation'

describe('describeTiming', () => {
  it('says immediately, hours, days, and whichever comes first', () => {
    expect(describeTiming(0, null)).toBe('as soon as it is posted')
    expect(describeTiming(30, null)).toBe('30 minutes after posting')
    expect(describeTiming(null, 360)).toBe('6 hours before it starts')
    expect(describeTiming(120, 2880)).toBe(
      '2 hours after posting, or 2 days before it starts, whichever comes first',
    )
    expect(describeTiming(null, null)).toBe('no time set')
  })
})

describe('toSave', () => {
  it('turns hours into minutes, blanks into none, and drops amounts a step does not use', () => {
    const steps = [
      { action: 'Agency' as const, afterPostHours: '2', beforeStartHours: '', amount: '9' },
      { action: 'AddIncentive' as const, afterPostHours: '', beforeStartHours: '12', amount: '50' },
    ]
    expect(toSave(steps, true, 150)).toEqual({
      isEnabled: true,
      incentiveCap: 150,
      steps: [
        { action: 'Agency', minutesAfterPost: 120, minutesBeforeStart: null, amount: 0 },
        { action: 'AddIncentive', minutesAfterPost: null, minutesBeforeStart: 720, amount: 50 },
      ],
    })
  })

  it('round-trips a saved step', () => {
    const draft = toDraft({
      position: 1,
      action: 'WidenRadius',
      minutesBeforeStart: 1440,
      amount: 50,
    })
    expect(draft).toEqual({
      action: 'WidenRadius',
      afterPostHours: '',
      beforeStartHours: '24',
      amount: '50',
    })
  })
})
