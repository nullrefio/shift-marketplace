import { useState } from 'react'
import { Button, ErrorState, Field } from '../components/ui'
import { ConsentHistory } from '../components/ConsentHistory'
import { NotificationsSkeleton } from '../components/Skeleton'
import { formatPhone } from '../lib/format'
import { useMyClinician, useSaveSmsConsent, useSmsConsent } from '../lib/queries'
import type { SmsConsent } from '../lib/api'

/**
 * The clinician's own text-message consent: the wording they agree to (versioned), the number, and every earlier decision.
 * Staff cannot set it; it is the clinician's to give and to take back, here or by replying STOP to a text.
 */
export default function TextMessages() {
  const me = useMyClinician()
  const clinicianId = me.data?.clinicianId
  const consent = useSmsConsent(clinicianId)

  if (me.isPending || (clinicianId && consent.isPending)) return <NotificationsSkeleton />
  if (me.isError) return <ErrorState error={me.error} />
  if (consent.isError)
    return <ErrorState error={consent.error} retry={() => void consent.refetch()} />
  if (!consent.data || !clinicianId) return null

  // Keyed by the saved number so the form starts again from what was saved after each change.
  return (
    <ConsentForm
      key={`${consent.data.optedIn}-${consent.data.phone ?? ''}`}
      clinicianId={clinicianId}
      consent={consent.data}
    />
  )
}

function ConsentForm({ clinicianId, consent }: { clinicianId: string; consent: SmsConsent }) {
  const save = useSaveSmsConsent()
  const [phone, setPhone] = useState(formatPhone(consent.phone))
  const [agreed, setAgreed] = useState(false)
  const changed = phone.trim() !== formatPhone(consent.phone)
  const canSave = agreed && phone.trim().length > 0 && (!consent.optedIn || changed)

  const turnOn = () =>
    save.mutate({
      clinicianId,
      body: { optIn: true, phone: phone.trim(), disclosureVersion: consent.disclosureVersion },
    })
  const turnOff = () => save.mutate({ clinicianId, body: { optIn: false } })

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Text messages</h1>
          <p>Get shift offers by text, and book one by replying YES.</p>
        </div>
      </div>

      <section className="panel consent-panel" aria-labelledby="consent-title">
        <div className="panel-head">
          <div className="row">
            <h2 id="consent-title">Text alerts</h2>
            <span className={consent.optedIn ? 'badge badge-success' : 'badge badge-neutral'}>
              {consent.optedIn ? 'On' : 'Off'}
            </span>
          </div>
        </div>
        <form
          className="consent-form"
          onSubmit={(e) => {
            e.preventDefault()
            if (canSave) turnOn()
          }}
        >
          <Field
            label="Mobile number"
            hint={
              consent.optedIn
                ? 'Texts go to this number. Reply STOP to any text to turn them off.'
                : 'We text this number only about shifts, your bookings and changes to them.'
            }
          >
            {(id) => (
              <input
                id={id}
                type="tel"
                autoComplete="tel"
                inputMode="tel"
                value={phone}
                onChange={(e) => setPhone(e.target.value)}
                placeholder="(212) 555-0124"
              />
            )}
          </Field>
          <label className="consent-agree">
            <input type="checkbox" checked={agreed} onChange={(e) => setAgreed(e.target.checked)} />
            <span>{consent.disclosureText}</span>
          </label>
          {save.isError && <ErrorState error={save.error} />}
          <div className="row">
            <Button type="submit" variant="primary" busy={save.isPending} disabled={!canSave}>
              {consent.optedIn ? 'Save number' : 'Turn on text messages'}
            </Button>
            {consent.optedIn && (
              <Button type="button" onClick={turnOff} disabled={save.isPending}>
                Turn off text messages
              </Button>
            )}
          </div>
        </form>
      </section>

      <section className="panel" aria-labelledby="consent-history-title">
        <div className="panel-head">
          <div className="row">
            <h2 id="consent-history-title">Your choices</h2>
            <span className="count">{consent.history.length}</span>
          </div>
        </div>
        <ConsentHistory events={consent.history} />
      </section>
    </>
  )
}
