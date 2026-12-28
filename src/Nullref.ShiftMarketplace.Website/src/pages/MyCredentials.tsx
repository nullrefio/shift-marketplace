import { CredentialUpload } from '../components/CredentialUpload'
import { MyScheduleSkeleton } from '../components/Skeleton'
import { ErrorState } from '../components/ui'
import { useMyClinician } from '../lib/queries'

/** The clinician's licenses and certifications: upload a new or renewed one and follow its review. */
export default function MyCredentials() {
  const me = useMyClinician()
  if (me.isError) return <ErrorState error={me.error} retry={() => void me.refetch()} />
  if (me.isPending) return <MyScheduleSkeleton />
  return (
    <>
      <div className="page-head">
        <div>
          <h1>My credentials</h1>
          <p>
            Upload a license or certification, or a renewed one. Once we have checked it, it counts
            toward the shifts you can take.
          </p>
        </div>
      </div>
      <CredentialUpload clinicianId={me.data.clinicianId} discipline={me.data.discipline} />
    </>
  )
}
