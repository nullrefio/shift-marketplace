import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { useQuery } from '@tanstack/react-query'
import * as api from '../lib/api'
import { EmptyState, ErrorState, Field } from '../components/ui'
import { EligibilitySkeleton, VerdictSkeleton } from '../components/Skeleton'
import { ShiftHeading } from '../components/ShiftSummary'
import { addDays, formatDay, formatTime, humanize, todayIso } from '../lib/format'
import { reasonText } from '../lib/eligibility'
import { useClinicians, useShifts } from '../lib/queries'

/** "Why wasn't this clinician offered that shift?" The same engine that decides offers and claims, shown requirement by requirement. */
export default function EligibilityExplain() {
  const [params] = useSearchParams()
  const [shiftId, setShiftId] = useState(params.get('shift') ?? '')
  const [clinicianId, setClinicianId] = useState('')
  const shifts = useShifts({
    from: addDays(todayIso(), -14),
    to: addDays(todayIso(), 14),
    pageSize: api.MAX_PAGE_SIZE,
  })
  const clinicians = useClinicians()
  const result = useQuery({
    queryKey: ['explain', shiftId, clinicianId],
    queryFn: () => api.fetchEligibility(shiftId, clinicianId),
    enabled: !!shiftId && !!clinicianId,
  })

  if (shifts.isPending || clinicians.isPending) return <EligibilitySkeleton />
  if (shifts.isError) return <ErrorState error={shifts.error} />
  if (clinicians.isError) return <ErrorState error={clinicians.error} />

  const shift = shifts.data.items.find((s) => s.shiftId === shiftId)

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Why wasn&apos;t this clinician offered that shift?</h1>
          <p>The same checks that decide offers and claims, requirement by requirement.</p>
        </div>
      </div>
      <div className="page-tools">
        <Field label="Shift">
          {(id) => (
            <select id={id} value={shiftId} onChange={(e) => setShiftId(e.target.value)}>
              <option value="">Choose a shift</option>
              {shifts.data.items.map((s) => (
                <option key={s.shiftId} value={s.shiftId}>
                  {formatDay(s.start)}, {formatTime(s.start)} · {s.facilityName} ·{' '}
                  {humanize(s.discipline)}
                </option>
              ))}
            </select>
          )}
        </Field>
        <Field label="Clinician">
          {(id) => (
            <select id={id} value={clinicianId} onChange={(e) => setClinicianId(e.target.value)}>
              <option value="">Choose a clinician</option>
              {clinicians.data.map((c) => (
                <option key={c.clinicianId} value={c.clinicianId}>
                  {c.lastName}, {c.firstName} ({humanize(c.discipline)})
                </option>
              ))}
            </select>
          )}
        </Field>
      </div>
      {shift && <ShiftHeading shift={shift} as="h2" />}
      {shift && clinicianId && (
        <>
          {result.isPending ? (
            <VerdictSkeleton />
          ) : result.isError ? (
            <ErrorState error={result.error} />
          ) : (
            <>
              <div className="kpis">
                <div
                  className={result.data.isEligible ? 'kpi' : 'kpi kpi-alert'}
                  role="status"
                  aria-labelledby="verdict-label"
                >
                  <div className="kpi-label" id="verdict-label">
                    Verdict
                  </div>
                  <div className="kpi-value">
                    {result.data.isEligible ? 'Eligible' : 'Not eligible'}
                  </div>
                  <div className="kpi-note">
                    {result.data.isEligible
                      ? 'This clinician meets every requirement, so they are offered the shift and can claim it.'
                      : 'At least one requirement is not met.'}
                  </div>
                </div>
              </div>
              <section className="panel" aria-labelledby="requirements-title">
                <div className="panel-head">
                  <h2 id="requirements-title">Requirements</h2>
                </div>
                <ul className="checks">
                  {result.data.met.map((m) => (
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
                  {result.data.unmet.map((u) => (
                    <li key={u.requirement}>
                      <span className="check-unmet" aria-hidden="true">
                        ✕
                      </span>
                      <span>
                        <span className="sr-only">Not met: </span>
                        {reasonText(u)}
                      </span>
                    </li>
                  ))}
                </ul>
              </section>
            </>
          )}
        </>
      )}
      {!(shiftId && clinicianId) && (
        <section className="panel">
          <EmptyState>Pick a shift and a clinician.</EmptyState>
        </section>
      )}
    </>
  )
}
