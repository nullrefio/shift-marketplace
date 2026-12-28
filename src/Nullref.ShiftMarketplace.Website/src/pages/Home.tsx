import { Navigate } from 'react-router-dom'
import { ONBOARDING_SKIPPED } from '../lib/onboarding'
import { useMyClinician } from '../lib/queries'
import { readStored } from '../lib/storage'
import { useAuth } from '../auth/auth'
import { RouteSkeleton } from '../components/Skeleton'
import Landing from './Landing'

/** The public landing page when signed out; otherwise sends each role to its own start page. */
export default function Home() {
  const { user, loading, signedIn, can } = useAuth()
  const me = useMyClinician(can('ShiftClaim'))
  if (!signedIn) return <Landing />
  if (loading || !user) return <RouteSkeleton label="Loading your account" />
  if (can('ShiftClaim')) {
    if (me.isPending) return <RouteSkeleton label="Loading your account" />
    // A clinician who has not finished setup lands on the wizard, unless they put it off for this session.
    if (me.data && !me.data.onboardedUtc && !readStored(ONBOARDING_SKIPPED))
      return <Navigate to="/onboarding" replace />
    return <Navigate to="/shifts" replace />
  }
  if (can('ShiftPost') && user.facilityId) return <Navigate to="/board" replace />
  if (can('MarginView')) return <Navigate to="/overview" replace />
  if (can('ReportView')) return <Navigate to="/ops" replace />
  return <p>Your role has no pages yet.</p>
}
