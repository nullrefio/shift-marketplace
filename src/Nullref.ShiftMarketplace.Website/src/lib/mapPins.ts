import { formatMoney, formatTime } from './format'

export type PinTone =
  'open' | 'requested' | 'incentive' | 'favourite' | 'candidate' | 'home' | 'facility'

export interface MapPin {
  id: string
  lat: number
  lng: number
  tone: PinTone
  title: string
  lines: string[]
  href?: string
}

export const PIN_LABELS: Record<PinTone, string> = {
  open: 'Open shifts',
  requested: 'You asked for one',
  incentive: 'Has an incentive',
  favourite: 'Favourite facility',
  candidate: 'Clinician',
  home: 'Your home',
  facility: 'The facility',
}

export const METERS_PER_MILE = 1609.344

export const milesToMeters = (miles: number) => miles * METERS_PER_MILE

export interface MapShift {
  shiftId: string
  facilityId: string
  facilityName: string
  facilityLatitude?: number | null
  facilityLongitude?: number | null
  start: string
  end: string
  payRate?: number | null
  incentiveAmount: number
  isFavoriteFacility?: boolean | null
  myRequestStatus?: string | null
}

/** One pin per facility. The most telling reason wins: a request you made, then an incentive, then a favourite. */
export function shiftPins(shifts: MapShift[]): MapPin[] {
  const byFacility = new Map<string, MapShift[]>()
  for (const s of shifts) {
    if (s.facilityLatitude == null || s.facilityLongitude == null) continue
    byFacility.set(s.facilityId, [...(byFacility.get(s.facilityId) ?? []), s])
  }
  return [...byFacility.values()].map((group) => {
    const sorted = [...group].sort((a, b) => a.start.localeCompare(b.start))
    const first = sorted[0]
    const tone: PinTone = sorted.some((s) => s.myRequestStatus === 'Pending')
      ? 'requested'
      : sorted.some((s) => s.incentiveAmount > 0)
        ? 'incentive'
        : sorted.some((s) => s.isFavoriteFacility)
          ? 'favourite'
          : 'open'
    const lines = sorted.slice(0, 4).map((s) => {
      const bonus = s.incentiveAmount > 0 ? ` +${formatMoney(s.incentiveAmount)}` : ''
      return `${s.start.slice(5, 10).replace('-', '/')} ${formatTime(s.start)} - ${formatTime(s.end)}, ${s.payRate == null ? '' : formatMoney(s.payRate) + '/hr'}${bonus}`
    })
    if (sorted.length > 4) lines.push(`and ${sorted.length - 4} more`)
    return {
      id: first.facilityId,
      lat: first.facilityLatitude!,
      lng: first.facilityLongitude!,
      tone,
      title: `${first.facilityName} (${sorted.length} open)`,
      lines,
      href: sorted.length === 1 ? `/shifts/${first.shiftId}` : undefined,
    }
  })
}

/** The tones present, in legend order, so the legend never lists a colour that is not on the map. */
export function legendTones(pins: MapPin[]): PinTone[] {
  const order: PinTone[] = [
    'requested',
    'incentive',
    'favourite',
    'open',
    'candidate',
    'facility',
    'home',
  ]
  const present = new Set(pins.map((p) => p.tone))
  return order.filter((t) => present.has(t))
}
