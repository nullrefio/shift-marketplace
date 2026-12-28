import { describe, expect, it } from 'vitest'
import { describeDistance, distanceMeters, facilityPoint, outsideBy } from './geo'

describe('distanceMeters', () => {
  it('is about 111 km for a degree of latitude', () => {
    const d = distanceMeters({ latitude: 33, longitude: -96.8 }, { latitude: 32, longitude: -96.8 })
    expect(d).toBeGreaterThan(111_000)
    expect(d).toBeLessThan(111_400)
  })
  it('is zero for the same place', () => {
    expect(distanceMeters({ latitude: 1, longitude: 2 }, { latitude: 1, longitude: 2 })).toBe(0)
  })
})

describe('describeDistance', () => {
  it('uses feet for a short way and miles for a long one', () => {
    expect(describeDistance(300)).toBe('1000 ft')
    expect(describeDistance(1930)).toBe('1.2 mi')
  })
})

describe('outsideBy', () => {
  const facility = { latitude: 32.78, longitude: -96.8 }
  it('is null inside the radius', () => {
    expect(outsideBy({ latitude: 32.7809, longitude: -96.8 }, facility, 400)).toBeNull()
  })
  it('gives the distance outside it', () => {
    const meters = outsideBy({ latitude: 32.98, longitude: -96.8 }, facility, 400)
    expect(meters).toBeGreaterThan(20_000)
  })
  it('is null when either place is unknown', () => {
    expect(outsideBy(null, facility, 400)).toBeNull()
    expect(outsideBy({ latitude: 1, longitude: 1 }, null, 400)).toBeNull()
  })
})

describe('facilityPoint', () => {
  it('needs both coordinates', () => {
    expect(facilityPoint({ facilityLatitude: 1 })).toBeNull()
    expect(facilityPoint({ facilityLatitude: 1, facilityLongitude: 2 })).toEqual({
      latitude: 1,
      longitude: 2,
    })
  })
})
