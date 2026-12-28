import { useState } from 'react'
import { Button, EmptyState, ErrorState } from '../components/ui'
import { KpiSkeleton } from '../components/Skeleton'
import { StatusBadge } from '../components/StatusBadge'
import { downloadCredentialDocument } from '../lib/api'
import type { CredentialDocument, CredentialDocumentStatus } from '../lib/api'
import { formatLocalDate, humanize } from '../lib/format'
import { credentialLabel } from '../lib/onboarding'
import {
  useApproveCredentialDocument,
  useCredentialReview,
  useRejectCredentialDocument,
} from '../lib/queries'

const TABS: CredentialDocumentStatus[] = ['Pending', 'Approved', 'Rejected']

/** Staff check each uploaded license or certification against the document, correct the expiry date if needed, then approve or turn it down. */
export default function CredentialReview() {
  const [status, setStatus] = useState<CredentialDocumentStatus>('Pending')
  const queue = useCredentialReview(status)

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Credential review</h1>
          <p>Open each document, check the expiry date, then approve or turn it down.</p>
        </div>
      </div>
      <div className="actions-row" role="tablist" aria-label="Review status">
        {TABS.map((t) => (
          <Button
            key={t}
            className="btn-sm"
            role="tab"
            aria-selected={t === status}
            variant={t === status ? 'primary' : undefined}
            onClick={() => setStatus(t)}
          >
            {humanize(t === 'Pending' ? 'Waiting' : t)}
          </Button>
        ))}
      </div>
      {queue.isError ? (
        <ErrorState error={queue.error} retry={() => void queue.refetch()} />
      ) : queue.isPending ? (
        <KpiSkeleton />
      ) : queue.data.length === 0 ? (
        <EmptyState>
          {status === 'Pending' ? 'Nothing is waiting for review.' : 'Nothing here yet.'}
        </EmptyState>
      ) : (
        <section className="panel" aria-label="Uploaded credentials">
          <ul className="doc-list">
            {queue.data.map((d) => (
              <ReviewRow key={d.documentId} doc={d} />
            ))}
          </ul>
        </section>
      )}
    </>
  )
}

function ReviewRow({ doc }: { doc: CredentialDocument }) {
  const approve = useApproveCredentialDocument()
  const reject = useRejectCredentialDocument()
  const [expiresOn, setExpiresOn] = useState(doc.expiresOn ?? '')
  const [reason, setReason] = useState('')
  const [rejecting, setRejecting] = useState(false)
  const error = approve.error ?? reject.error

  return (
    <li className="doc-row">
      <div>
        <strong>{doc.clinicianName}</strong> · {credentialLabel(doc)}
        <div className="muted">
          {doc.fileName} · uploaded {formatLocalDate(doc.uploadedUtc)}
          {doc.status !== 'Pending' && doc.reviewedUtc
            ? ` · reviewed ${formatLocalDate(doc.reviewedUtc)}`
            : ''}
        </div>
        {doc.rejectReason && <div className="doc-reason">{doc.rejectReason}</div>}
        {error && <ErrorState error={error} />}
      </div>
      <div className="row">
        <Button
          className="btn-sm"
          onClick={() =>
            void downloadCredentialDocument(doc.clinicianId, doc.documentId, doc.fileName)
          }
        >
          Open
        </Button>
        {doc.status === 'Pending' ? (
          rejecting ? (
            <>
              <label className="sr-only" htmlFor={`reason-${doc.documentId}`}>
                Reason
              </label>
              <input
                id={`reason-${doc.documentId}`}
                placeholder="Why?"
                value={reason}
                onChange={(e) => setReason(e.target.value)}
              />
              <Button
                className="btn-sm"
                variant="danger"
                busy={reject.isPending}
                disabled={reason.trim() === ''}
                onClick={() => reject.mutate({ documentId: doc.documentId, reason })}
              >
                Turn down
              </Button>
              <Button className="btn-sm" onClick={() => setRejecting(false)}>
                Cancel
              </Button>
            </>
          ) : (
            <>
              <label className="sr-only" htmlFor={`exp-${doc.documentId}`}>
                Expiry date
              </label>
              <input
                id={`exp-${doc.documentId}`}
                type="date"
                value={expiresOn}
                onChange={(e) => setExpiresOn(e.target.value)}
              />
              <Button
                className="btn-sm"
                variant="primary"
                busy={approve.isPending}
                onClick={() =>
                  approve.mutate({ documentId: doc.documentId, expiresOn: expiresOn || undefined })
                }
              >
                Approve
              </Button>
              <Button className="btn-sm" onClick={() => setRejecting(true)}>
                Turn down
              </Button>
            </>
          )
        ) : (
          <StatusBadge status={doc.status} />
        )}
      </div>
    </li>
  )
}
