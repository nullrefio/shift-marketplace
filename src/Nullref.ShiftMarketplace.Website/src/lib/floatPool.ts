import type { FloatPoolMember } from './api'

/** Where a pool member works: their chosen units, or every unit of the facility when they have not narrowed it. */
export function describeUnits(member: Pick<FloatPoolMember, 'homeUnitNames'>): string {
  return member.homeUnitNames.length ? member.homeUnitNames.join(', ') : 'All units'
}

/** The wait before the agency is offered a shift, in words. */
export function describeWait(minutes: number): string {
  if (minutes <= 0) return 'at once'
  if (minutes < 60) return `after ${minutes} minutes`
  const hours = minutes / 60
  return `after ${Number.isInteger(hours) ? hours : hours.toFixed(1)} ${hours === 1 ? 'hour' : 'hours'}`
}
