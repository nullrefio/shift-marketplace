import { useState } from 'react'
import { Link } from 'react-router-dom'
import { EmptyState, ErrorState, Field, PagedRows, Pager, Spinner } from '../components/ui'
import { KpiSkeleton } from '../components/Skeleton'
import type { ColumnBone } from '../components/Skeleton'
import type { Discipline } from '../lib/api'
import { formatDate, humanize } from '../lib/format'
import { daysLeftText, urgency } from '../lib/onboarding'
import { useCredentialExpiry, useCredentialExpirySummary } from '../lib/queries'

const WINDOWS = [30, 60, 90] as const
const PAGE_SIZE = 25
const EXPIRY_COLUMNS: ColumnBone[] = [
  { person: true },
  { w: '60%' },
  { w: '50%' },
  { w: '40%' },
  { num: true },
]
const DISCIPLINES: Discipline[] = [
  'RegisteredNurse',
  'LicensedPracticalNurse',
  'RespiratoryTherapist',
  'PhysicalTherapist',
]

/** Credentials that run out soon, soonest first, with the confirmed shifts that would start after they do. */
export default function CredentialExpiry() {
  const [days, setDays] = useState<number>(90)
  const [discipline, setDiscipline] = useState<Discipline | ''>('')
  const [pageNumber, setPageNumber] = useState(1)
  const summary = useCredentialExpirySummary(days, discipline || undefined)
  const rows = useCredentialExpiry(days, discipline || undefined, {
    pageNumber,
    pageSize: PAGE_SIZE,
  })

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Expiring credentials</h1>
          <p>
            Licenses and certifications that run out soon, so they are renewed before a shift is
            lost.
          </p>
        </div>
      </div>
      <div className="row filter-bar">
        <Field label="Look ahead">
          {(id) => (
            <select
              id={id}
              value={days}
              onChange={(e) => {
                setDays(Number(e.target.value))
                setPageNumber(1)
              }}
            >
              {WINDOWS.map((w) => (
                <option key={w} value={w}>
                  {w} days
                </option>
              ))}
            </select>
          )}
        </Field>
        <Field label="Discipline">
          {(id) => (
            <select
              id={id}
              value={discipline}
              onChange={(e) => {
                setDiscipline(e.target.value as Discipline | '')
                setPageNumber(1)
              }}
            >
              <option value="">All</option>
              {DISCIPLINES.map((d) => (
                <option key={d} value={d}>
                  {humanize(d)}
                </option>
              ))}
            </select>
          )}
        </Field>
      </div>
      {summary.isError ? (
        <ErrorState error={summary.error} retry={() => void summary.refetch()} />
      ) : summary.isPending ? (
        <KpiSkeleton />
      ) : (
        <div className="kpis">
          <div className="kpi">
            <div className="kpi-label">Within 30 days</div>
            <div className="kpi-value">{summary.data.within30}</div>
          </div>
          <div className="kpi">
            <div className="kpi-label">Within 60 days</div>
            <div className="kpi-value">{summary.data.within60}</div>
          </div>
          <div className="kpi">
            <div className="kpi-label">Within 90 days</div>
            <div className="kpi-value">{summary.data.within90}</div>
          </div>
          <div className="kpi">
            <div className="kpi-label">Booked shifts at risk</div>
            <div className="kpi-value">{summary.data.shiftsAtRisk}</div>
          </div>
        </div>
      )}
      {rows.isError ? (
        <ErrorState error={rows.error} retry={() => void rows.refetch()} />
      ) : rows.isPending ? (
        <Spinner label="Loading the credentials" />
      ) : rows.data.items.length === 0 ? (
        <EmptyState>No credentials run out in the next {days} days.</EmptyState>
      ) : (
        <section className="panel" aria-label="Expiring credentials">
          <PagedRows
            loading={rows.isPlaceholderData}
            cols={EXPIRY_COLUMNS}
            label="Loading the credentials"
          >
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th scope="col">Clinician</th>
                    <th scope="col">Credential</th>
                    <th scope="col">Expires</th>
                    <th scope="col">Left</th>
                    <th scope="col">Booked shifts at risk</th>
                  </tr>
                </thead>
                <tbody>
                  {rows.data.items.map((r) => (
                    <tr key={r.credentialSnapshotId}>
                      <th scope="row">
                        {r.clinicianName}
                        <div className="muted">{humanize(r.clinicianDiscipline)}</div>
                      </th>
                      <td>
                        {r.certification
                          ? `${r.certification.toUpperCase()} certification`
                          : `${r.state ?? ''} license`}
                      </td>
                      <td>{formatDate(r.expiresOn)}</td>
                      <td className={`expiry-${urgency(r.daysLeft)}`}>
                        {daysLeftText(r.daysLeft)}
                      </td>
                      <td>{r.shiftsAtRisk > 0 ? r.shiftsAtRisk : '-'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </PagedRows>
          <Pager
            pageNumber={rows.data.pageNumber}
            pageSize={rows.data.pageSize}
            totalItems={rows.data.totalItems}
            onPage={setPageNumber}
            busy={rows.isPlaceholderData}
          />
          <p className="muted panel-body">
            Reviewing a renewal? <Link to="/credentials/review">Open the review queue</Link>.
          </p>
        </section>
      )}
    </>
  )
}
