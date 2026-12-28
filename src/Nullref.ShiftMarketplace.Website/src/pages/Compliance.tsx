import { useState } from 'react'
import { Button, EmptyState, ErrorState, Field, Spinner } from '../components/ui'
import * as api from '../lib/api'
import { formatDate, formatDateTime, humanize, todayIso } from '../lib/format'
import { useCompliance } from '../lib/queries'
import { lastFullMonth, monthBounds } from '../lib/reviewMonth'
import { useFacilityChoice } from '../lib/useFacilityChoice'

/** Every worked shift in a date range with the credentials that were valid on the shift date, who approved, and the check-in and out. */
export default function Compliance() {
  const { facilityId, own, facilities, chosen, setChosen } = useFacilityChoice()
  const initial = monthBounds(lastFullMonth(todayIso()))
  const [from, setFrom] = useState(initial.from)
  const [to, setTo] = useState(initial.to)
  const rows = useCompliance(facilityId, from, to)
  const [busy, setBusy] = useState(false)
  const [failure, setFailure] = useState<string | null>(null)

  const exportCsv = async () => {
    if (!facilityId) return
    setBusy(true)
    setFailure(null)
    try {
      await api.downloadCompliance(facilityId, from, to)
    } catch (e) {
      setFailure(e instanceof Error ? e.message : 'The export failed.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <div className="page-head no-print">
        <div>
          <h1>Compliance export</h1>
          <p>Who worked each shift, and what had been checked on the day it was worked</p>
        </div>
        <div className="page-tools">
          {!own && (
            <Field label="Facility">
              {(id) => (
                <select id={id} value={chosen} onChange={(e) => setChosen(e.target.value)}>
                  {facilities.data?.map((f) => (
                    <option key={f.facilityId} value={f.facilityId}>
                      {f.name}
                    </option>
                  ))}
                </select>
              )}
            </Field>
          )}
          <Field label="From">
            {(id) => (
              <input
                id={id}
                type="date"
                value={from}
                max={to}
                onChange={(e) => setFrom(e.target.value)}
              />
            )}
          </Field>
          <Field label="To">
            {(id) => (
              <input
                id={id}
                type="date"
                value={to}
                min={from}
                onChange={(e) => setTo(e.target.value)}
              />
            )}
          </Field>
        </div>
      </div>

      <div className="actions-row no-print">
        <Button className="btn-sm" onClick={() => window.print()}>
          Print
        </Button>
        <Button
          className="btn-sm"
          variant="primary"
          busy={busy}
          disabled={!rows.data?.length}
          onClick={() => void exportCsv()}
        >
          Download CSV
        </Button>
      </div>
      {failure && (
        <p className="field-error" role="alert">
          {failure}
        </p>
      )}

      {from > to ? (
        <EmptyState>The end date is before the start date.</EmptyState>
      ) : !facilityId || rows.isPending ? (
        <Spinner label="Loading worked shifts" />
      ) : rows.isError ? (
        <ErrorState error={rows.error} retry={() => void rows.refetch()} />
      ) : rows.data.length === 0 ? (
        <EmptyState>
          No shifts were worked between {formatDate(from)} and {formatDate(to)}.
        </EmptyState>
      ) : (
        <section className="panel" aria-label="Worked shifts">
          <div className="table-wrap">
            <table className="data-table compliance-table">
              <thead>
                <tr>
                  <th scope="col">Shift</th>
                  <th scope="col">Clinician</th>
                  <th scope="col">Valid on the shift date</th>
                  <th scope="col">Approved by</th>
                  <th scope="col">Checked in</th>
                  <th scope="col">Checked out</th>
                </tr>
              </thead>
              <tbody>
                {rows.data.map((r) => (
                  <tr key={r.bookingId}>
                    <td>
                      <strong>{formatDate(r.shiftDate)}</strong>
                      <div className="muted">
                        {r.unitName}, {humanize(r.discipline)}
                      </div>
                    </td>
                    <td>{r.clinicianName}</td>
                    <td>
                      {r.credentialsRecorded ? (
                        <span className="credential-list">{r.credentials.join('; ')}</span>
                      ) : (
                        <span className="muted">Not recorded when this shift was booked</span>
                      )}
                    </td>
                    <td>{r.approvedBy}</td>
                    <td className="nowrap">{r.checkedIn ? formatDateTime(r.checkedIn) : '-'}</td>
                    <td className="nowrap">{r.checkedOut ? formatDateTime(r.checkedOut) : '-'}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <div className="panel-foot">
            <span>{rows.data.length} worked shifts. Times are the facility&apos;s local time.</span>
          </div>
        </section>
      )}
    </>
  )
}
