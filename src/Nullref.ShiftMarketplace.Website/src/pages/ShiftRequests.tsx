import { lazy, Suspense, useMemo, useState } from 'react'
import type { ReactNode } from 'react'
import { Link, useParams } from 'react-router-dom'
import { useAuth } from '../auth/auth'
import { Button, ConfirmDialog, ErrorState } from '../components/ui'
import { CandidatesSkeleton, ShiftRequestsSkeleton } from '../components/Skeleton'
import { Avatar } from '../components/Avatar'
import { Icon } from '../components/Icon'
import { EscalationTimeline } from '../components/EscalationTimeline'
import { Meter } from '../components/Meter'
import { ShiftFacts, ShiftHeading, ShiftRates } from '../components/ShiftSummary'
import { StatusBadge } from '../components/StatusBadge'
import { formatDay } from '../lib/format'
import type { MapPin } from '../lib/mapPins'
import {
  useAcceptRequest,
  useAddFavorite,
  useDeclineRequest,
  useEligibleClinicians,
  useRequests,
  useShift,
} from '../lib/queries'

const MapView = lazy(() => import('../components/MapView'))

/** Candidates listed under "Who could work this shift". */
const CANDIDATES_SHOWN = 25

/** Requests on one shift, ranked (favourites, then reliability, then experience in the unit, then who asked first), and who else could work it. */
export default function ShiftRequests() {
  const { id = '' } = useParams()
  const { user } = useAuth()
  const shift = useShift(id)
  const requests = useRequests(id)
  const eligible = useEligibleClinicians(id)
  // Home locations only come back for agency staff, so facility users never get a map.
  const candidatePins = useMemo<MapPin[]>(() => {
    const pins: MapPin[] = (eligible.data ?? [])
      .slice(0, CANDIDATES_SHOWN)
      .filter((c) => c.homeLatitude != null && c.homeLongitude != null)
      .map((c) => ({
        id: c.clinicianId,
        lat: c.homeLatitude!,
        lng: c.homeLongitude!,
        tone: 'candidate' as const,
        title: c.name,
        lines: [
          c.distanceMiles == null ? '' : `${Math.round(c.distanceMiles)} mi from the facility`,
        ].filter(Boolean),
      }))
    const f = shift.data
    if (pins.length > 0 && f?.facilityLatitude != null && f.facilityLongitude != null) {
      pins.push({
        id: 'facility',
        lat: f.facilityLatitude,
        lng: f.facilityLongitude,
        tone: 'facility',
        title: f.facilityName,
        lines: ['The facility'],
      })
    }
    return pins
  }, [eligible.data, shift.data])
  const accept = useAcceptRequest()
  const decline = useDeclineRequest()
  const favorite = useAddFavorite()
  const [pending, setPending] = useState<{
    requestId: string
    name: string
    kind: 'accept' | 'decline'
  } | null>(null)

  if (shift.isPending || requests.isPending) return <ShiftRequestsSkeleton />
  if (shift.isError) return <ErrorState error={shift.error} />
  if (requests.isError) return <ErrorState error={requests.error} />
  const s = shift.data
  const facilityId = s.facilityId
  const error = accept.error ?? decline.error ?? favorite.error
  const canFavourite = !!user?.facilityId
  const addFavourite = (clinicianId: string) => favorite.mutate({ facilityId, clinicianId })

  return (
    <>
      <nav className="breadcrumb" aria-label="Breadcrumb">
        <Link to="/board">Fill board</Link>
        <span aria-hidden="true">/</span>
        <span>{s.facilityName}</span>
        <span aria-hidden="true">/</span>
        <span aria-current="page">{formatDay(s.start)} shift</span>
      </nav>
      <ShiftHeading shift={s} />
      <div className="detail-grid">
        <div className="detail-aside">
          <ShiftFacts shift={s} />
          <ShiftRates shift={s} />
          <EscalationTimeline shiftId={id} />
        </div>
        <div className="detail-main">
          <section className="panel" aria-labelledby="requests-title">
            <div className="panel-head">
              <div className="row">
                <h2 id="requests-title">Requests</h2>
                <span className="count">{requests.data.length}</span>
              </div>
            </div>
            {error && <ErrorState error={error} />}
            {requests.data.length === 0 ? (
              <div className="empty-inline">
                <Icon name="bell" size={24} />
                <div>
                  <strong>Nobody has asked for this shift yet</strong>
                  <p>
                    Matching clinicians are below. Adding an incentive from the fill board tells
                    them again.
                  </p>
                </div>
              </div>
            ) : (
              <div className="table-wrap">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th scope="col" className="num">
                        #
                      </th>
                      <th scope="col">Clinician</th>
                      <th scope="col">Reliability</th>
                      <th scope="col" className="num">
                        Years in unit
                      </th>
                      <th scope="col" className="num">
                        Distance
                      </th>
                      <th scope="col">Status</th>
                      <th scope="col">
                        <span className="sr-only">Actions</span>
                      </th>
                    </tr>
                  </thead>
                  <tbody>
                    {requests.data.map((r) => (
                      <tr key={r.requestId}>
                        <td className="num muted">{r.rank || '-'}</td>
                        <td>
                          <Person name={r.clinicianName} favourite={r.isFavorite}>
                            {!r.stillEligible && (
                              <span className="tag tag-warning">No longer meets a requirement</span>
                            )}
                          </Person>
                          {r.note && <div className="muted small">“{r.note}”</div>}
                        </td>
                        <td>
                          <Meter value={r.reliabilityScore} low={60} high={90} />
                        </td>
                        <td className="num">{r.yearsInUnit ?? '-'}</td>
                        <td className="num nowrap">{miles(r.distanceMiles)}</td>
                        <td>
                          <StatusBadge status={r.status} />
                        </td>
                        <td>
                          <div className="row row-end">
                            {r.status === 'Pending' && (
                              <>
                                <Button
                                  variant="primary"
                                  className="btn-sm"
                                  disabled={!r.stillEligible}
                                  onClick={() =>
                                    setPending({
                                      requestId: r.requestId,
                                      name: r.clinicianName,
                                      kind: 'accept',
                                    })
                                  }
                                >
                                  Accept
                                </Button>
                                <Button
                                  className="btn-sm"
                                  onClick={() =>
                                    setPending({
                                      requestId: r.requestId,
                                      name: r.clinicianName,
                                      kind: 'decline',
                                    })
                                  }
                                >
                                  Decline
                                </Button>
                              </>
                            )}
                            {canFavourite && !r.isFavorite && (
                              <Button
                                variant="quiet"
                                className="btn-sm"
                                onClick={() => addFavourite(r.clinicianId)}
                              >
                                Add favourite
                              </Button>
                            )}
                          </div>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </section>

          <section className="panel" aria-labelledby="eligible-title">
            <div className="panel-head">
              <div>
                <h2 id="eligible-title">Who could work this shift</h2>
                <p>
                  Credentialed, available and not blocked, favourites and the most reliable first
                </p>
              </div>
              <Link to={`/eligibility?shift=${s.shiftId}`} className="small">
                Why are others not offered?
              </Link>
            </div>
            {eligible.isPending ? (
              <CandidatesSkeleton />
            ) : eligible.isError ? (
              <ErrorState error={eligible.error} retry={() => void eligible.refetch()} />
            ) : eligible.data.length === 0 ? (
              <div className="empty-inline">
                <Icon name="shield" size={24} />
                <div>
                  <strong>Nobody currently qualifies</strong>
                  <p>See why clinicians are not offered this shift.</p>
                </div>
              </div>
            ) : (
              <>
                <div className="table-wrap">
                  <table className="data-table">
                    <thead>
                      <tr>
                        <th scope="col">Clinician</th>
                        <th scope="col">Reliability</th>
                        <th scope="col" className="num">
                          Years in unit
                        </th>
                        <th scope="col" className="num">
                          Distance
                        </th>
                        {canFavourite && (
                          <th scope="col">
                            <span className="sr-only">Actions</span>
                          </th>
                        )}
                      </tr>
                    </thead>
                    <tbody>
                      {eligible.data.slice(0, CANDIDATES_SHOWN).map((c) => (
                        <tr key={c.clinicianId}>
                          <td>
                            <Person name={c.name} favourite={c.isFavorite} />
                          </td>
                          <td>
                            <Meter value={c.reliabilityScore} low={60} high={90} />
                          </td>
                          <td className="num">{c.yearsInUnit ?? '-'}</td>
                          <td className="num nowrap">{miles(c.distanceMiles)}</td>
                          {canFavourite && (
                            <td className="num">
                              {!c.isFavorite && (
                                <Button
                                  variant="quiet"
                                  className="btn-sm"
                                  onClick={() => addFavourite(c.clinicianId)}
                                >
                                  Add favourite
                                </Button>
                              )}
                            </td>
                          )}
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
                {candidatePins.length > 0 && (
                  <Suspense fallback={<div className="skeleton" style={{ height: 320 }} />}>
                    <MapView label="Where the candidates live" pins={candidatePins} height={320} />
                  </Suspense>
                )}
                {eligible.data.length > CANDIDATES_SHOWN && (
                  <div className="panel-foot">
                    Showing the first {CANDIDATES_SHOWN} of {eligible.data.length}
                  </div>
                )}
              </>
            )}
          </section>
        </div>
      </div>
      <ConfirmDialog
        open={pending !== null}
        title={pending?.kind === 'accept' ? `Book ${pending.name}?` : `Decline ${pending?.name}?`}
        consequence={
          pending?.kind === 'accept' ? (
            <p>
              This books the clinician for the shift and declines every other request. Everyone
              affected is told.
            </p>
          ) : (
            <p>The clinician is told their request was declined. This cannot be undone.</p>
          )
        }
        confirmLabel={pending?.kind === 'accept' ? 'Book clinician' : 'Decline request'}
        danger={pending?.kind === 'decline'}
        busy={accept.isPending || decline.isPending}
        onCancel={() => setPending(null)}
        onConfirm={() => {
          if (!pending) return
          const vars = { shiftId: id, requestId: pending.requestId }
          const options = { onSettled: () => setPending(null) }
          if (pending.kind === 'accept') accept.mutate(vars, options)
          else decline.mutate(vars, options)
        }}
      />
    </>
  )
}

function Person({
  name,
  favourite,
  children,
}: {
  name: string
  favourite: boolean
  children?: ReactNode
}) {
  return (
    <div className="person-cell">
      <Avatar name={name} />
      <span className="person-name">
        {name}
        {favourite && <span className="tag tag-warning">★ Favourite</span>}
        {children}
      </span>
    </div>
  )
}

function miles(distance: number | null | undefined): string {
  return distance == null ? '-' : `${Math.round(distance)} mi`
}
