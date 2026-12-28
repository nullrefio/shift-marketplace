import { useState } from 'react'
import { useParams } from 'react-router-dom'
import { Button, ErrorState, Field } from '../components/ui'
import { ShiftDetailSkeleton } from '../components/Skeleton'
import { ShiftFacts, ShiftHeading, ShiftRates } from '../components/ShiftSummary'
import { humanize } from '../lib/format'
import {
  useClaim,
  useMyEligibility,
  useRequestShift,
  useShift,
  useWithdrawRequest,
} from '../lib/queries'

/** One shift, which of its requirements the clinician meets, and how to take it (claim at once, or ask the facility). */
export default function ShiftDetail() {
  const { id = '' } = useParams()
  const shift = useShift(id)
  const eligibility = useMyEligibility(id)
  const claim = useClaim()
  const request = useRequestShift()
  const withdraw = useWithdrawRequest()
  const [note, setNote] = useState('')

  if (shift.isPending || eligibility.isPending) return <ShiftDetailSkeleton />
  if (shift.isError) return <ErrorState error={shift.error} retry={() => void shift.refetch()} />
  const s = shift.data
  const open = s.status === 'Open'
  const pending = s.myRequestStatus === 'Pending'
  const error = claim.error ?? request.error ?? withdraw.error

  return (
    <>
      <ShiftHeading shift={s} />
      <div className="detail-grid">
        <div className="detail-aside">
          <ShiftFacts shift={s} />
          <ShiftRates shift={s} />
        </div>
        <div className="detail-main">
          {open && eligibility.data?.isEligible && (
            <section className="panel" aria-labelledby="take-title">
              <div className="panel-head">
                <h2 id="take-title">
                  {s.claimMode === 'InstantBook' ? 'Take this shift' : 'Ask for this shift'}
                </h2>
              </div>
              <div className="panel-body">
                {s.claimMode === 'InstantBook' ? (
                  <Button variant="primary" busy={claim.isPending} onClick={() => claim.mutate(id)}>
                    Claim it now
                  </Button>
                ) : pending ? (
                  <div className="row">
                    <p>Your request is waiting for the facility.</p>
                    <Button busy={withdraw.isPending} onClick={() => withdraw.mutate(id)}>
                      Withdraw request
                    </Button>
                  </div>
                ) : (
                  <div className="stack">
                    <Field label="Note to the facility (optional)">
                      {(fid) => (
                        <textarea
                          id={fid}
                          value={note}
                          maxLength={1000}
                          onChange={(e) => setNote(e.target.value)}
                        />
                      )}
                    </Field>
                    <Button
                      variant="primary"
                      busy={request.isPending}
                      onClick={() => request.mutate({ id, note })}
                    >
                      Ask for this shift
                    </Button>
                  </div>
                )}
                {error && <ErrorState error={error} />}
              </div>
            </section>
          )}

          {eligibility.data && (
            <section className="panel" aria-labelledby="requirements-title">
              <div className="panel-head">
                <h2 id="requirements-title">Requirements</h2>
              </div>
              <ul className="checks">
                {eligibility.data.met.map((m) => (
                  <li key={m}>
                    <span className="check-met" aria-hidden="true">
                      ✓
                    </span>
                    <span>
                      <span className="sr-only">Met: </span>
                      {humanize(m)}
                    </span>
                  </li>
                ))}
                {eligibility.data.unmet.map((u) => (
                  <li key={u.requirement}>
                    <span className="check-unmet" aria-hidden="true">
                      ✕
                    </span>
                    <span>
                      <span className="sr-only">Not met: </span>
                      {humanize(u.requirement)}: {u.message}
                    </span>
                  </li>
                ))}
              </ul>
            </section>
          )}
        </div>
      </div>
    </>
  )
}
