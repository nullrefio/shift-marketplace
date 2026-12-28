import { Navigate, useParams } from 'react-router-dom'
import { useAuth } from '../auth/auth'
import { ErrorState } from '../components/ui'
import { RouteSkeleton } from '../components/Skeleton'
import { useShortLink } from '../lib/queries'

/** The `/s/:code` link in a text message: finds the shift and goes to the page that suits who is signed in. */
export default function ShortLink() {
  const { code } = useParams()
  const { can } = useAuth()
  const target = useShortLink(code)

  if (target.isPending) return <RouteSkeleton label="Opening the shift" />
  if (target.isError)
    return (
      <section className="stack" role="alert">
        <h1>This link does not open a shift</h1>
        <p>It may have been mistyped, or it is not meant for your account.</p>
        <ErrorState error={target.error} />
      </section>
    )

  const id = target.data.shiftId
  return <Navigate to={can('ShiftClaim') ? `/shifts/${id}` : `/board/${id}`} replace />
}
