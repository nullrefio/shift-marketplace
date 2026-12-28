import { useState } from 'react'
import { useAuth } from '../auth/auth'
import { useFacilities } from './queries'

/** The facility a page is about: a facility user's own, or one agency staff pick (the first until they choose). */
export function useFacilityChoice() {
  const { user } = useAuth()
  const facilities = useFacilities()
  const [chosen, setChosen] = useState('')
  const own = user?.facilityId ?? undefined
  const facilityId = own ?? (chosen || facilities.data?.[0]?.facilityId)
  return { facilityId, own: !!own, facilities, chosen: chosen || facilityId || '', setChosen }
}
