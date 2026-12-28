const EARTH_RADIUS_METERS = 6371008.8
const METERS_PER_MILE = 1609.344
const FEET_PER_METER = 3.28084

export type Point = { latitude: number; longitude: number }

/** Great-circle distance in whole meters (the same sphere the server uses, to within a few meters). */
export function distanceMeters(a: Point, b: Point): number {
  const rad = (d: number) => (d * Math.PI) / 180
  const dLat = rad(b.latitude - a.latitude)
  const dLon = rad(b.longitude - a.longitude)
  const h =
    Math.sin(dLat / 2) ** 2 +
    Math.cos(rad(a.latitude)) * Math.cos(rad(b.latitude)) * Math.sin(dLon / 2) ** 2
  return Math.round(2 * EARTH_RADIUS_METERS * Math.asin(Math.min(1, Math.sqrt(h))))
}

/** `1.2 mi`, or `300 ft` for a short way. */
export function describeDistance(meters: number): string {
  if (meters < 800) return `${Math.round((meters * FEET_PER_METER) / 50) * 50} ft`
  return `${Math.round((meters / METERS_PER_MILE) * 10) / 10} mi`
}

/** The facility's place when the booking carries one. */
export function facilityPoint(b: {
  facilityLatitude?: number | null
  facilityLongitude?: number | null
}): Point | null {
  return b.facilityLatitude == null || b.facilityLongitude == null
    ? null
    : { latitude: b.facilityLatitude, longitude: b.facilityLongitude }
}

/** How far outside the radius the reading is, or null when it is inside or either place is unknown. */
export function outsideBy(
  reading: Point | null,
  facility: Point | null,
  radiusMeters: number,
): number | null {
  if (!reading || !facility) return null
  const meters = distanceMeters(reading, facility)
  return meters > radiusMeters ? meters : null
}

/** One reading of where the person is, or null when they decline, the browser cannot say, or it takes too long. Never throws. */
export function readPosition(timeoutMs = 8000): Promise<Point | null> {
  return new Promise((resolve) => {
    if (typeof navigator === 'undefined' || !navigator.geolocation) return resolve(null)
    navigator.geolocation.getCurrentPosition(
      (p) => resolve({ latitude: p.coords.latitude, longitude: p.coords.longitude }),
      () => resolve(null),
      { enableHighAccuracy: true, timeout: timeoutMs, maximumAge: 60_000 },
    )
  })
}
