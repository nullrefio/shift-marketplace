import { describe, expect, it } from 'vitest'
import { groupByDay, hasArrivalDetails, senderLabel, telHref } from './shiftDay'
import type { ShiftMessage } from './api'

const msg = (id: string, sentUtc: string): ShiftMessage => ({
  messageId: id,
  bookingId: 'b',
  senderName: 'Dana',
  senderRole: 'Clinician',
  isMine: false,
  body: 'Hello',
  sentUtc,
})

describe('senderLabel', () => {
  it('says Clinician, Facility or Agency', () => {
    expect(senderLabel('Clinician')).toBe('Clinician')
    expect(senderLabel('FacilityManager')).toBe('Facility')
    expect(senderLabel('FacilityScheduler')).toBe('Facility')
    expect(senderLabel('Admin')).toBe('Agency')
  })
})

describe('telHref', () => {
  it('keeps digits and a leading plus', () => {
    expect(telHref('(312) 555-0100')).toBe('tel:3125550100')
    expect(telHref('+1 312 555 0100')).toBe('tel:+13125550100')
  })
  it('gives nothing for a short or missing number', () => {
    expect(telHref('ext 4')).toBeNull()
    expect(telHref(null)).toBeNull()
  })
})

describe('hasArrivalDetails', () => {
  it('is true when any detail is filled in', () => {
    expect(hasArrivalDetails({ parkingNotes: 'Garage B' })).toBe(true)
    expect(hasArrivalDetails({ reportToName: '  ' })).toBe(false)
    expect(hasArrivalDetails({})).toBe(false)
  })
})

describe('groupByDay', () => {
  it('groups consecutive messages sent on the same day', () => {
    const groups = groupByDay([
      msg('1', '2026-10-14T15:00:00Z'),
      msg('2', '2026-10-14T16:00:00Z'),
      msg('3', '2026-10-16T16:00:00Z'),
    ])
    expect(groups.map((g) => g.items.length)).toEqual([2, 1])
  })
})
