import type { Booking, ShiftMessage } from './api'
import { parseUtc } from './format'

/** Who wrote a message, in the words the thread uses. */
export function senderLabel(role: ShiftMessage['senderRole']): string {
  if (role === 'Clinician') return 'Clinician'
  if (role === 'FacilityManager' || role === 'FacilityScheduler') return 'Facility'
  return 'Agency'
}

/** A `tel:` link for a number written any way, or null when there are no digits. */
export function telHref(phone: string | null | undefined): string | null {
  const digits = (phone ?? '').replace(/[^\d+]/g, '')
  return digits.length >= 7 ? `tel:${digits}` : null
}

type Arrival = Pick<
  Booking,
  'arrivalInstructions' | 'parkingNotes' | 'reportToName' | 'reportToPhone' | 'orientationNote'
>

/** True when there is anything to show about getting to the unit. */
export function hasArrivalDetails(b: Arrival): boolean {
  return [
    b.arrivalInstructions,
    b.parkingNotes,
    b.reportToName,
    b.reportToPhone,
    b.orientationNote,
  ].some((v) => !!v && v.trim() !== '')
}

/** Messages grouped by calendar day (local), oldest first, for the thread's day headings. */
export function groupByDay(messages: ShiftMessage[]): { day: string; items: ShiftMessage[] }[] {
  const groups: { day: string; items: ShiftMessage[] }[] = []
  for (const m of messages) {
    const day = parseUtc(m.sentUtc).toLocaleDateString('en-US', {
      weekday: 'short',
      month: 'short',
      day: 'numeric',
    })
    const last = groups[groups.length - 1]
    if (last?.day === day) last.items.push(m)
    else groups.push({ day, items: [m] })
  }
  return groups
}
