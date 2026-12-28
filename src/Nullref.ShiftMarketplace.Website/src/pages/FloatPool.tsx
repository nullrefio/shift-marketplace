import { useState } from 'react'
import { Button, EmptyState, ErrorState, Field } from '../components/ui'
import { PreferencesSkeleton } from '../components/Skeleton'
import { useFacilityChoice } from '../lib/useFacilityChoice'
import {
  useAddFloatPoolMember,
  useFloatPool,
  useRemoveFloatPoolMember,
  useSaveFloatPoolSettings,
  useUnits,
} from '../lib/queries'
import { describeUnits, describeWait } from '../lib/floatPool'
import { formatDate, formatMoney } from '../lib/format'
import type { FloatPool as Pool } from '../lib/api'

/** The facility's own staff who pick up its open shifts before the agency is asked. */
export default function FloatPool() {
  const { facilityId, own, facilities, chosen, setChosen } = useFacilityChoice()
  const pool = useFloatPool(facilityId)

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Float pool</h1>
          <p>
            Your own clinicians, offered each new shift first. The agency is asked only if nobody in
            the pool takes it.
          </p>
        </div>
        <div className="page-tools">
          {!own && facilities.data && (
            <Field label="Facility">
              {(id) => (
                <select id={id} value={chosen} onChange={(e) => setChosen(e.target.value)}>
                  {facilities.data.map((f) => (
                    <option key={f.facilityId} value={f.facilityId}>
                      {f.name}
                    </option>
                  ))}
                </select>
              )}
            </Field>
          )}
        </div>
      </div>
      {!facilityId && <EmptyState>Choose a facility to see its pool.</EmptyState>}
      {facilityId && pool.isPending && <PreferencesSkeleton />}
      {facilityId && pool.isError && (
        <ErrorState error={pool.error} retry={() => void pool.refetch()} />
      )}
      {facilityId && pool.data && <PoolView key={facilityId} pool={pool.data} />}
    </>
  )
}

function PoolView({ pool }: { pool: Pool }) {
  const facilityId = pool.facilityId
  const units = useUnits(facilityId)
  const add = useAddFloatPoolMember()
  const remove = useRemoveFloatPoolMember()
  const settings = useSaveFloatPoolSettings()
  const [email, setEmail] = useState('')
  const [picked, setPicked] = useState<string[]>([])
  const [wait, setWait] = useState(String(pool.firstMinutes))
  const [saved, setSaved] = useState(false)

  const active = pool.members.filter((m) => m.isActive)
  const former = pool.members.filter((m) => !m.isActive)
  const hours = active.reduce((sum, m) => sum + m.hoursWorked, 0)

  return (
    <div className="stack">
      <section className="panel" aria-labelledby="pool-members">
        <div className="panel-head">
          <h2 id="pool-members">In the pool</h2>
          <span className="muted">
            {active.length} {active.length === 1 ? 'clinician' : 'clinicians'} · {hours.toFixed(1)}{' '}
            hours worked
          </span>
        </div>
        {active.length === 0 ? (
          <div className="panel-body">
            <EmptyState>Nobody is in your pool yet. Invite a clinician below.</EmptyState>
          </div>
        ) : (
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col">Clinician</th>
                  <th scope="col">Units</th>
                  <th scope="col">Since</th>
                  <th scope="col">Shifts</th>
                  <th scope="col">Hours</th>
                  <th scope="col">
                    <span className="sr-only">Actions</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {active.map((m) => (
                  <tr key={m.clinicianId}>
                    <td>
                      {m.name}
                      <div className="muted">{m.email}</div>
                    </td>
                    <td>{describeUnits(m)}</td>
                    <td className="nowrap">{formatDate(m.activeFrom)}</td>
                    <td>{m.shiftsWorked}</td>
                    <td>{m.hoursWorked.toFixed(1)}</td>
                    <td>
                      <Button
                        className="btn-sm"
                        aria-label={`Remove ${m.name} from the pool`}
                        busy={remove.isPending}
                        onClick={() => remove.mutate({ facilityId, clinicianId: m.clinicianId })}
                      >
                        Remove
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        {remove.isError && (
          <div className="panel-body">
            <ErrorState error={remove.error} />
          </div>
        )}
      </section>

      <section className="panel" aria-labelledby="pool-invite">
        <div className="panel-head">
          <h2 id="pool-invite">Invite a clinician</h2>
        </div>
        <form
          className="panel-body stack"
          onSubmit={(e) => {
            e.preventDefault()
            add.mutate(
              { facilityId, email: email.trim(), homeUnitIds: picked },
              {
                onSuccess: () => {
                  setEmail('')
                  setPicked([])
                },
              },
            )
          }}
        >
          <Field label="Email" hint="They must already have a clinician account">
            {(id) => (
              <input
                id={id}
                type="email"
                required
                value={email}
                onChange={(e) => setEmail(e.target.value)}
              />
            )}
          </Field>
          {units.data && units.data.length > 0 && (
            <fieldset className="stack">
              <legend>Units they cover</legend>
              <p className="muted small">Leave all unticked to cover every unit.</p>
              <div className="row">
                {units.data
                  .filter((u) => u.isActive)
                  .map((u) => (
                    <label key={u.facilityUnitId} className="check">
                      <input
                        type="checkbox"
                        checked={picked.includes(u.facilityUnitId)}
                        onChange={(e) =>
                          setPicked(
                            e.target.checked
                              ? [...picked, u.facilityUnitId]
                              : picked.filter((x) => x !== u.facilityUnitId),
                          )
                        }
                      />
                      {u.name}
                    </label>
                  ))}
              </div>
            </fieldset>
          )}
          {add.isError && <ErrorState error={add.error} />}
          <div className="row">
            <Button type="submit" variant="primary" busy={add.isPending} disabled={!email.trim()}>
              Add to pool
            </Button>
          </div>
        </form>
      </section>

      <section className="panel" aria-labelledby="pool-wait">
        <div className="panel-head">
          <h2 id="pool-wait">Before the agency</h2>
        </div>
        <form
          className="panel-body stack"
          onSubmit={(e) => {
            e.preventDefault()
            settings.mutate(
              { facilityId, firstMinutes: Math.max(0, Math.round(Number(wait) || 0)) },
              { onSuccess: () => setSaved(true) },
            )
          }}
        >
          <Field label="Minutes the pool has each new shift to itself">
            {(id) => (
              <input
                id={id}
                type="number"
                min={0}
                max={1440}
                value={wait}
                onChange={(e) => {
                  setSaved(false)
                  setWait(e.target.value)
                }}
              />
            )}
          </Field>
          <p className="muted">
            The agency is offered a shift {describeWait(Number(wait) || 0)} if the pool has not
            taken it. Pool shifts carry a platform fee of {formatMoney(pool.feePerHour)} an hour
            instead of an agency rate.
          </p>
          {settings.isError && <ErrorState error={settings.error} />}
          <div className="row">
            <Button type="submit" variant="primary" busy={settings.isPending}>
              Save
            </Button>
            {saved && <span role="status">Saved.</span>}
          </div>
        </form>
      </section>

      {former.length > 0 && (
        <section className="panel" aria-labelledby="pool-former">
          <div className="panel-head">
            <h2 id="pool-former">Left the pool</h2>
          </div>
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col">Clinician</th>
                  <th scope="col">Left</th>
                  <th scope="col">Shifts</th>
                  <th scope="col">Hours</th>
                </tr>
              </thead>
              <tbody>
                {former.map((m) => (
                  <tr key={m.clinicianId}>
                    <td>{m.name}</td>
                    <td className="nowrap">{formatDate(m.activeTo)}</td>
                    <td>{m.shiftsWorked}</td>
                    <td>{m.hoursWorked.toFixed(1)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}
    </div>
  )
}
