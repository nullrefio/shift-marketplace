import { useState } from 'react'
import { Button, EmptyState, ErrorState, Field, PagedRows, Pager, Spinner } from '../components/ui'
import type { ColumnBone } from '../components/Skeleton'
import * as api from '../lib/api'
import { formatLocal } from '../lib/format'
import { useAudit } from '../lib/queries'

const AUDIT_COLUMNS: ColumnBone[] = [{ w: '60%' }, { w: '70%' }, { w: '80%' }, { w: '50%' }]

/** The areas an event can belong to: the feature of the command that wrote it. */
const AREAS = [
  'Booking',
  'Shift',
  'RateCard',
  'Credential',
  'Facility',
  'FacilityPreference',
  'Value',
  'Clinician',
  'User',
  'Report',
  'BusinessReview',
]

/** The append-only record of who changed what. Admins and account managers only. */
export default function AuditLog() {
  const [from, setFrom] = useState('')
  const [to, setTo] = useState('')
  const [entityType, setEntityType] = useState('')
  const [text, setText] = useState('')
  const [pageNumber, setPageNumber] = useState(1)
  const [busy, setBusy] = useState(false)
  const [failure, setFailure] = useState<string | null>(null)

  const filter: api.AuditFilter = {
    from: from || undefined,
    to: to || undefined,
    entityType: entityType || undefined,
    text: text.trim() || undefined,
  }
  const log = useAudit({ ...filter, pageNumber, pageSize: 50 })
  const change = (apply: () => void) => {
    apply()
    setPageNumber(1)
  }

  const exportCsv = async () => {
    setBusy(true)
    setFailure(null)
    try {
      await api.downloadAudit(filter)
    } catch (e) {
      setFailure(e instanceof Error ? e.message : 'The export failed.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Audit log</h1>
          <p>
            Every change to a booking, shift, rate, credential, sign-off or setting, and who made it
          </p>
        </div>
        <div className="page-tools">
          <Field label="From">
            {(id) => (
              <input
                id={id}
                type="date"
                value={from}
                onChange={(e) => change(() => setFrom(e.target.value))}
              />
            )}
          </Field>
          <Field label="To">
            {(id) => (
              <input
                id={id}
                type="date"
                value={to}
                onChange={(e) => change(() => setTo(e.target.value))}
              />
            )}
          </Field>
          <Field label="Area">
            {(id) => (
              <select
                id={id}
                value={entityType}
                onChange={(e) => change(() => setEntityType(e.target.value))}
              >
                <option value="">All areas</option>
                {AREAS.map((a) => (
                  <option key={a} value={a}>
                    {a}
                  </option>
                ))}
              </select>
            )}
          </Field>
          <Field label="Contains">
            {(id) => (
              <input
                id={id}
                type="search"
                value={text}
                maxLength={80}
                onChange={(e) => change(() => setText(e.target.value))}
              />
            )}
          </Field>
        </div>
      </div>

      <div className="actions-row">
        <Button className="btn-sm" variant="primary" busy={busy} onClick={() => void exportCsv()}>
          Download CSV
        </Button>
      </div>
      {failure && (
        <p className="field-error" role="alert">
          {failure}
        </p>
      )}

      {log.isPending ? (
        <Spinner label="Loading the audit log" />
      ) : log.isError ? (
        <ErrorState error={log.error} retry={() => void log.refetch()} />
      ) : log.data.items.length === 0 ? (
        <EmptyState>No events match these filters.</EmptyState>
      ) : (
        <section className="panel" aria-label="Audit events">
          <PagedRows
            loading={log.isPlaceholderData}
            cols={AUDIT_COLUMNS}
            label="Loading the audit log"
          >
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th scope="col">When</th>
                    <th scope="col">Who</th>
                    <th scope="col">What</th>
                    <th scope="col">Area</th>
                  </tr>
                </thead>
                <tbody>
                  {log.data.items.map((e) => (
                    <tr key={e.auditEventId}>
                      <td className="nowrap">{formatLocal(e.occurredUtc)}</td>
                      <td>
                        {e.actorName ?? 'Not signed in'}
                        {e.actorRole && <div className="muted">{e.actorRole}</div>}
                      </td>
                      <td>{e.summary ?? e.action}</td>
                      <td>{e.entityType}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </PagedRows>
          <Pager
            pageNumber={log.data.pageNumber}
            pageSize={log.data.pageSize}
            totalItems={log.data.totalItems}
            onPage={setPageNumber}
            busy={log.isPlaceholderData}
          />
        </section>
      )}
    </>
  )
}
