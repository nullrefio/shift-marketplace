import { describe, expect, it } from 'vitest'
import { legendTones, milesToMeters, shiftPins, type MapShift } from './mapPins'

const shift = (o: Partial<MapShift> = {}): MapShift => ({
  shiftId: 's1',
  facilityId: 'f1',
  facilityName: 'Mercy',
  facilityLatitude: 32.7,
  facilityLongitude: -96.8,
  start: '2026-10-30T07:00:00',
  end: '2026-10-30T19:00:00',
  payRate: 60,
  incentiveAmount: 0,
  ...o,
})

describe('shiftPins', () => {
  it('groups shifts by facility', () => {
    const pins = shiftPins([
      shift(),
      shift({ shiftId: 's2' }),
      shift({ shiftId: 's3', facilityId: 'f2' }),
    ])
    expect(pins).toHaveLength(2)
    expect(pins[0].title).toContain('2 open')
    expect(pins[0].href).toBeUndefined()
  })
  it('links a single shift straight to it', () => {
    expect(shiftPins([shift()])[0].href).toBe('/shifts/s1')
  })
  it('skips facilities without coordinates', () => {
    expect(shiftPins([shift({ facilityLatitude: null })])).toHaveLength(0)
  })
  it('picks the tone by importance', () => {
    expect(shiftPins([shift({ isFavoriteFacility: true })])[0].tone).toBe('favourite')
    expect(shiftPins([shift({ isFavoriteFacility: true, incentiveAmount: 10 })])[0].tone).toBe(
      'incentive',
    )
    expect(shiftPins([shift({ incentiveAmount: 10, myRequestStatus: 'Pending' })])[0].tone).toBe(
      'requested',
    )
  })
  it('caps the popup lines', () => {
    const many = Array.from({ length: 6 }, (_, i) => shift({ shiftId: `s${i}` }))
    expect(shiftPins(many)[0].lines).toHaveLength(5)
  })
})

describe('map helpers', () => {
  it('converts miles to meters', () => expect(milesToMeters(10)).toBeCloseTo(16093.44))
  it('lists only tones present', () => {
    const pins = shiftPins([shift({ incentiveAmount: 5 })])
    expect(legendTones(pins)).toEqual(['incentive'])
  })
})
