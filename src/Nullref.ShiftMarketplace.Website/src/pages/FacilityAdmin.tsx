import { useState } from 'react'
import { BaselineEditor } from '../components/BaselineEditor'
import { BudgetEditor } from '../components/BudgetEditor'
import { EmptyState, ErrorState, Field } from '../components/ui'
import { PageHeadBones } from '../components/Skeleton'
import { formatMoney, humanize } from '../lib/format'
import {
  useFacilities,
  useRateCards,
  useSaveFacilityUnit,
  useSetFacilityGeofence,
  useSetFacilityOrientationNote,
  useSetSwapApproval,
  useUnits,
} from '../lib/queries'
import type { FacilityUnit } from '../lib/api'
import { Button } from '../components/ui'
import { useFacilityChoice } from '../lib/useFacilityChoice'
import { useAuth } from '../auth/auth'

type Tab = 'rates' | 'budget'

/** One facility's money settings for agency staff: its rate cards (read here), the savings baseline and the monthly budgets. */
export default function FacilityAdmin() {
  const { can } = useAuth()
  const { facilityId, facilities, chosen, setChosen } = useFacilityChoice()
  const [tab, setTab] = useState<Tab>('rates')

  if (facilities.isPending) return <PageHeadBones />
  if (facilities.isError) return <ErrorState error={facilities.error} />

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Facilities</h1>
          <p>Rates, savings baseline and budgets</p>
        </div>
        <div className="page-tools">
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
        </div>
      </div>
      <div className="segmented tabs" role="group" aria-label="Facility settings">
        <button type="button" aria-pressed={tab === 'rates'} onClick={() => setTab('rates')}>
          Rates and baseline
        </button>
        <button type="button" aria-pressed={tab === 'budget'} onClick={() => setTab('budget')}>
          Budget
        </button>
      </div>
      {!facilityId ? (
        <EmptyState>No facilities yet.</EmptyState>
      ) : tab === 'rates' ? (
        <>
          <RateCards facilityId={facilityId} />
          {can('BaselineManage') && <BaselineEditor facilityId={facilityId} />}
          {can('FacilityManage') && <SwapSetting facilityId={facilityId} />}
          {can('FacilityManage') && <OrientationSetting facilityId={facilityId} />}
          {can('FacilityManage') && <GeofenceSetting facilityId={facilityId} />}
          {can('FacilityManage') && <ArrivalSettings facilityId={facilityId} />}
        </>
      ) : (
        <BudgetEditor facilityId={facilityId} />
      )}
    </>
  )
}

function RateCards({ facilityId }: { facilityId: string }) {
  const cards = useRateCards(facilityId)
  return (
    <section className="panel" aria-labelledby="rates-title">
      <div className="panel-head">
        <div>
          <h2 id="rates-title">Rate cards</h2>
          <p>Bill and pay rate per role and shift type. Set when a facility is onboarded.</p>
        </div>
      </div>
      {cards.isError ? (
        <ErrorState error={cards.error} retry={() => void cards.refetch()} />
      ) : cards.isPending ? null : cards.data.length === 0 ? (
        <EmptyState>No rate cards for this facility.</EmptyState>
      ) : (
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th scope="col">Role</th>
                <th scope="col">Shift</th>
                <th scope="col" className="num">
                  Bill
                </th>
                <th scope="col" className="num">
                  Pay
                </th>
              </tr>
            </thead>
            <tbody>
              {cards.data.map((c) => (
                <tr key={c.rateCardId}>
                  <td className="strong">{humanize(c.discipline)}</td>
                  <td>{humanize(c.shiftType)}</td>
                  <td className="num">{formatMoney(c.billRate)}</td>
                  <td className="num">{formatMoney(c.payRate)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}

/** Whether a swap between two clinicians has to be approved by a user at the facility, or goes through at once. */
function SwapSetting({ facilityId }: { facilityId: string }) {
  const facilities = useFacilities()
  const save = useSetSwapApproval()
  const facility = facilities.data?.find((f) => f.facilityId === facilityId)
  if (!facility) return null
  return (
    <section className="panel" aria-labelledby="swap-setting">
      <div className="panel-head">
        <div>
          <h2 id="swap-setting">Shift swaps</h2>
          <p>
            When a clinician gives a booked shift to a colleague, the facility can approve it first
            or let it go through at once.
          </p>
        </div>
      </div>
      <div className="panel-body stack">
        <label className="check">
          <input
            type="checkbox"
            checked={facility.swapNeedsApproval}
            disabled={save.isPending}
            onChange={(e) => save.mutate({ facility, swapNeedsApproval: e.target.checked })}
          />{' '}
          A facility user approves each swap
        </label>
        {save.isError && <ErrorState error={save.error} />}
      </div>
    </section>
  )
}

function OrientationSetting({ facilityId }: { facilityId: string }) {
  const facilities = useFacilities()
  const save = useSetFacilityOrientationNote()
  const facility = facilities.data?.find((f) => f.facilityId === facilityId)
  const [draft, setDraft] = useState<{ id: string; text: string } | null>(null)
  if (!facility) return null
  const text = draft?.id === facilityId ? draft.text : (facility.orientationNote ?? '')
  return (
    <section className="panel" aria-labelledby="orientation-setting">
      <div className="panel-head">
        <div>
          <h2 id="orientation-setting">First-shift orientation</h2>
          <p>
            Shown to a clinician before their first shift here, and flagged to your team on the
            board.
          </p>
        </div>
      </div>
      <div className="panel-body stack">
        <Field label="Orientation note">
          {(id) => (
            <textarea
              id={id}
              rows={3}
              maxLength={500}
              value={text}
              onChange={(e) => setDraft({ id: facilityId, text: e.target.value })}
            />
          )}
        </Field>
        <div>
          <Button
            variant="primary"
            busy={save.isPending}
            disabled={text === (facility.orientationNote ?? '')}
            onClick={() => save.mutate({ facility, note: text })}
          >
            Save note
          </Button>
        </div>
        {save.isError && <ErrorState error={save.error} />}
      </div>
    </section>
  )
}

function ArrivalSettings({ facilityId }: { facilityId: string }) {
  const units = useUnits(facilityId)
  return (
    <section className="panel" aria-labelledby="arrival-setting">
      <div className="panel-head">
        <div>
          <h2 id="arrival-setting">Arrival details by unit</h2>
          <p>Where to go, where to park and who to ask for. Clinicians see this once booked.</p>
        </div>
      </div>
      <div className="panel-body stack">
        {units.isError ? (
          <ErrorState error={units.error} />
        ) : units.isPending ? (
          <p className="muted">Loading units...</p>
        ) : units.data.length === 0 ? (
          <EmptyState>No units yet.</EmptyState>
        ) : (
          units.data.map((u) => (
            <UnitArrivalForm key={u.facilityUnitId} facilityId={facilityId} unit={u} />
          ))
        )}
      </div>
    </section>
  )
}

function UnitArrivalForm({ facilityId, unit }: { facilityId: string; unit: FacilityUnit }) {
  const save = useSaveFacilityUnit()
  const [f, setF] = useState({
    arrivalInstructions: unit.arrivalInstructions ?? '',
    parkingNotes: unit.parkingNotes ?? '',
    reportToName: unit.reportToName ?? '',
    reportToPhone: unit.reportToPhone ?? '',
  })
  const set = (k: keyof typeof f) => (e: { target: { value: string } }) =>
    setF({ ...f, [k]: e.target.value })
  return (
    <form
      className="stack"
      aria-label={`${unit.name} arrival details`}
      onSubmit={(e) => {
        e.preventDefault()
        save.mutate({ facilityId, unit, changes: f })
      }}
    >
      <h3>{unit.name}</h3>
      <Field label="How to get in">
        {(id) => (
          <textarea
            id={id}
            rows={2}
            maxLength={500}
            value={f.arrivalInstructions}
            onChange={set('arrivalInstructions')}
          />
        )}
      </Field>
      <Field label="Parking">
        {(id) => (
          <input id={id} maxLength={300} value={f.parkingNotes} onChange={set('parkingNotes')} />
        )}
      </Field>
      <div className="row">
        <Field label="Ask for">
          {(id) => (
            <input id={id} maxLength={100} value={f.reportToName} onChange={set('reportToName')} />
          )}
        </Field>
        <Field label="Phone">
          {(id) => (
            <input id={id} maxLength={40} value={f.reportToPhone} onChange={set('reportToPhone')} />
          )}
        </Field>
      </div>
      <div>
        <Button type="submit" variant="primary" busy={save.isPending}>
          Save {unit.name}
        </Button>
      </div>
      {save.isError && <ErrorState error={save.error} />}
    </form>
  )
}

function GeofenceSetting({ facilityId }: { facilityId: string }) {
  const facilities = useFacilities()
  const save = useSetFacilityGeofence()
  const facility = facilities.data?.find((f) => f.facilityId === facilityId)
  const [draft, setDraft] = useState<{ id: string; text: string } | null>(null)
  if (!facility) return null
  const text = draft?.id === facilityId ? draft.text : String(facility.geofenceRadiusMeters)
  const meters = Number(text)
  const valid = Number.isInteger(meters) && meters >= 50 && meters <= 5000
  return (
    <section className="panel" aria-labelledby="geofence-setting">
      <div className="panel-head">
        <div>
          <h2 id="geofence-setting">Check-in area</h2>
          <p>
            A clinician who checks in or out farther than this from the facility is asked to
            confirm, and you see how far away they were when you sign off their hours.
          </p>
        </div>
      </div>
      <div className="panel-body stack">
        <Field label="Radius in meters" hint="Between 50 and 5000">
          {(id) => (
            <input
              id={id}
              type="number"
              min={50}
              max={5000}
              value={text}
              onChange={(e) => setDraft({ id: facilityId, text: e.target.value })}
            />
          )}
        </Field>
        <div>
          <Button
            variant="primary"
            busy={save.isPending}
            disabled={!valid || meters === facility.geofenceRadiusMeters}
            onClick={() => save.mutate({ facility, meters })}
          >
            Save radius
          </Button>
        </div>
        {save.isError && <ErrorState error={save.error} />}
      </div>
    </section>
  )
}
