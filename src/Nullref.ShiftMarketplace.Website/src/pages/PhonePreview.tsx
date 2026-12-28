import { useMemo, useState } from 'react'
import { EmptyState, ErrorState, Field, Spinner } from '../components/ui'
import { PhoneFrame } from '../components/PhoneFrame'
import { usePhoneClinicians, usePhone, usePhoneReply } from '../lib/queries'

/** What a clinician's phone shows, live, with a composer that texts back as them: reply YES and the shift is booked. */
export default function PhonePreview() {
  const clinicians = usePhoneClinicians()
  const [chosen, setChosen] = useState<string>('')
  const [filter, setFilter] = useState('')
  const reply = usePhoneReply()

  const options = useMemo(() => {
    const all = clinicians.data ?? []
    const q = filter.trim().toLowerCase()
    return (q ? all.filter((c) => c.name.toLowerCase().includes(q)) : all).slice(0, 100)
  }, [clinicians.data, filter])
  const clinicianId = chosen || options[0]?.clinicianId
  const phone = usePhone(clinicianId)

  if (clinicians.isPending) return <Spinner label="Loading clinicians" />
  if (clinicians.isError)
    return <ErrorState error={clinicians.error} retry={() => void clinicians.refetch()} />

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Clinician&apos;s phone</h1>
          <p>What this clinician received, and their replies.</p>
        </div>
      </div>

      <div className="phone-layout">
        <section className="panel phone-picker" aria-labelledby="pick-title">
          <div className="panel-head">
            <h2 id="pick-title">Clinician</h2>
          </div>
          <div className="stack panel-body">
            <Field label="Find by name">
              {(id) => <input id={id} value={filter} onChange={(e) => setFilter(e.target.value)} />}
            </Field>
            <Field label="Clinician" hint="Only clinicians with a phone number are listed.">
              {(id) => (
                <select
                  id={id}
                  value={clinicianId ?? ''}
                  onChange={(e) => setChosen(e.target.value)}
                >
                  {options.map((c) => (
                    <option key={c.clinicianId} value={c.clinicianId}>
                      {c.name}, {c.number}
                    </option>
                  ))}
                </select>
              )}
            </Field>
            <p className="muted">
              The phone refreshes every few seconds. Type YES in the message box to reply to the
              last shift offered.
            </p>
          </div>
        </section>

        <div className="phone-stage">
          {!clinicianId && <EmptyState>No clinician has a phone number yet.</EmptyState>}
          {clinicianId && phone.isPending && <Spinner label="Loading the phone" />}
          {phone.isError && <ErrorState error={phone.error} retry={() => void phone.refetch()} />}
          {reply.isError && <ErrorState error={reply.error} />}
          {phone.data && (
            <PhoneFrame
              key={phone.data.clinicianId}
              phone={phone.data}
              sending={reply.isPending}
              onSend={(body) => reply.mutate({ clinicianId: phone.data.clinicianId, body })}
            />
          )}
        </div>
      </div>
    </>
  )
}
