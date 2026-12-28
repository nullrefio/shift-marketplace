import { useRef, useState } from 'react'
import { Link, useNavigate } from 'react-router-dom'
import { CredentialUpload } from '../components/CredentialUpload'
import { MyScheduleSkeleton } from '../components/Skeleton'
import { Button, ErrorState, Field } from '../components/ui'
import { humanize } from '../lib/format'
import { nextStep, ONBOARDING_SKIPPED, STEP_TITLES } from '../lib/onboarding'
import {
  useCompleteOnboarding,
  useMyClinician,
  useOnboarding,
  useSaveOnboardingProfile,
  useSaveUnitExperience,
  useUnitExperience,
} from '../lib/queries'
import { writeStored } from '../lib/storage'
import type { Clinician, Discipline, UnitType } from '../lib/api'

const DISCIPLINES: Discipline[] = [
  'RegisteredNurse',
  'LicensedPracticalNurse',
  'RespiratoryTherapist',
  'PhysicalTherapist',
]
const UNITS: UnitType[] = [
  'MedSurg',
  'Icu',
  'Er',
  'Pediatrics',
  'Nicu',
  'LaborAndDelivery',
  'Telemetry',
  'OrPacu',
  'Rehab',
]

/** First sign-in setup: about you, where you have worked, when you can work, texts, and your licenses. Required steps gate "Finish". */
export default function Onboarding() {
  const me = useMyClinician()
  const clinicianId = me.data?.clinicianId
  const onboarding = useOnboarding(clinicianId)
  const [chosen, setChosen] = useState<string | null>(null)
  // The step to open first is picked once, so finishing a step does not move the page out from under the clinician.
  const opening = useRef<string | null>(null)
  const complete = useCompleteOnboarding()
  const navigate = useNavigate()

  if (me.isError) return <ErrorState error={me.error} retry={() => void me.refetch()} />
  if (onboarding.isError)
    return <ErrorState error={onboarding.error} retry={() => void onboarding.refetch()} />
  if (me.isPending || onboarding.isPending || !clinicianId) return <MyScheduleSkeleton />

  const steps = onboarding.data.steps
  opening.current ??= nextStep(steps) ?? 'credentials'
  const current = chosen ?? opening.current

  const finish = () =>
    complete.mutate(
      { clinicianId },
      {
        onSuccess: () => {
          writeStored(ONBOARDING_SKIPPED, null)
          void navigate('/shifts')
        },
      },
    )

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Welcome. Let's get you set up</h1>
          <p>A few details so we only offer you shifts you can take.</p>
        </div>
        <Button
          onClick={() => {
            writeStored(ONBOARDING_SKIPPED, '1')
            void navigate('/shifts')
          }}
        >
          Do this later
        </Button>
      </div>

      <ol className="wizard-steps" aria-label="Setup steps">
        {steps.map((s, i) => (
          <li key={s.key}>
            <button
              type="button"
              className={`wizard-step${s.key === current ? ' is-current' : ''}${s.done ? ' is-done' : ''}`}
              aria-current={s.key === current ? 'step' : undefined}
              onClick={() => setChosen(s.key)}
            >
              <span aria-hidden="true">{s.done ? '✓' : i + 1}</span> {STEP_TITLES[s.key] ?? s.key}
              {!s.required && <small className="muted"> optional</small>}
            </button>
          </li>
        ))}
      </ol>

      {current === 'profile' && <ProfileStep clinician={me.data} />}
      {current === 'units' && <UnitsStep clinicianId={clinicianId} />}
      {current === 'availability' && (
        <section className="panel">
          <div className="panel-head">
            <h2>When you can work</h2>
          </div>
          <div className="panel-body stack">
            <p>
              Tell us the days and times you are free and we will skip shifts that do not fit. You
              can change this any time.
            </p>
            <Link className="btn" to="/availability">
              Set my availability
            </Link>
          </div>
        </section>
      )}
      {current === 'texts' && (
        <section className="panel">
          <div className="panel-head">
            <h2>Text messages</h2>
          </div>
          <div className="panel-body stack">
            <p>Get shift offers by text and book one by replying YES. It is your choice.</p>
            <Link className="btn" to="/text-messages">
              Choose text message settings
            </Link>
          </div>
        </section>
      )}
      {current === 'credentials' && (
        <CredentialUpload clinicianId={clinicianId} discipline={me.data.discipline} />
      )}

      {complete.isError && <ErrorState error={complete.error} />}
      <div className="row">
        <Button
          variant="primary"
          busy={complete.isPending}
          disabled={!onboarding.data.canComplete}
          onClick={finish}
        >
          Finish setup
        </Button>
        {!onboarding.data.canComplete && (
          <span className="muted">Finish the steps without "optional" first.</span>
        )}
      </div>
    </>
  )
}

function ProfileStep({ clinician }: { clinician: Clinician }) {
  const save = useSaveOnboardingProfile()
  const [phone, setPhone] = useState(clinician.phone ?? '')
  const [postal, setPostal] = useState(clinician.homePostalCode ?? '')
  const [state, setState] = useState(clinician.homeState ?? '')
  const [discipline, setDiscipline] = useState<Discipline>(
    clinician.discipline === 'Unknown' ? 'RegisteredNurse' : clinician.discipline,
  )
  const [radius, setRadius] = useState(String(clinician.travelRadiusMiles || 25))

  return (
    <section className="panel" aria-labelledby="profile-title">
      <div className="panel-head">
        <h2 id="profile-title">About you</h2>
      </div>
      <form
        className="panel-body stack"
        onSubmit={(e) => {
          e.preventDefault()
          save.mutate({
            clinicianId: clinician.clinicianId,
            body: {
              phone,
              homePostalCode: postal,
              homeState: state.toUpperCase(),
              discipline,
              travelRadiusMiles: Number(radius),
            },
          })
        }}
      >
        <Field label="Mobile number">
          {(id) => (
            <input id={id} type="tel" value={phone} onChange={(e) => setPhone(e.target.value)} />
          )}
        </Field>
        <Field label="Discipline">
          {(id) => (
            <select
              id={id}
              value={discipline}
              onChange={(e) => setDiscipline(e.target.value as Discipline)}
            >
              {DISCIPLINES.map((d) => (
                <option key={d} value={d}>
                  {humanize(d)}
                </option>
              ))}
            </select>
          )}
        </Field>
        <Field label="Home postal code">
          {(id) => <input id={id} value={postal} onChange={(e) => setPostal(e.target.value)} />}
        </Field>
        <Field label="Home state" hint="Two letters, like TX.">
          {(id) => (
            <input id={id} value={state} maxLength={2} onChange={(e) => setState(e.target.value)} />
          )}
        </Field>
        <Field label="How far will you travel, in miles?">
          {(id) => (
            <input
              id={id}
              type="number"
              min={5}
              max={150}
              value={radius}
              onChange={(e) => setRadius(e.target.value)}
            />
          )}
        </Field>
        {save.isError && <ErrorState error={save.error} />}
        {save.isSuccess && <p role="status">Saved.</p>}
        <div className="row">
          <Button type="submit" variant="primary" busy={save.isPending}>
            Save
          </Button>
        </div>
      </form>
    </section>
  )
}

function UnitsStep({ clinicianId }: { clinicianId: string }) {
  const units = useUnitExperience(clinicianId)
  const save = useSaveUnitExperience()
  const [unit, setUnit] = useState<UnitType>('Icu')
  const [years, setYears] = useState('1')

  return (
    <section className="panel" aria-labelledby="units-title">
      <div className="panel-head">
        <h2 id="units-title">Where you have worked</h2>
      </div>
      <form
        className="panel-body stack"
        onSubmit={(e) => {
          e.preventDefault()
          save.mutate({ clinicianId, unitType: unit, years: Number(years) })
        }}
      >
        <p>Add each kind of unit you have worked in and for how long.</p>
        <Field label="Unit">
          {(id) => (
            <select id={id} value={unit} onChange={(e) => setUnit(e.target.value as UnitType)}>
              {UNITS.map((u) => (
                <option key={u} value={u}>
                  {humanize(u)}
                </option>
              ))}
            </select>
          )}
        </Field>
        <Field label="Years of experience">
          {(id) => (
            <input
              id={id}
              type="number"
              min={0}
              max={60}
              value={years}
              onChange={(e) => setYears(e.target.value)}
            />
          )}
        </Field>
        {save.isError && <ErrorState error={save.error} />}
        <div className="row">
          <Button type="submit" variant="primary" busy={save.isPending}>
            Add unit
          </Button>
        </div>
        {units.data && units.data.length > 0 && (
          <ul className="tags" aria-label="Units added">
            {units.data.map((u) => (
              <li className="tag" key={u.unitType}>
                {humanize(u.unitType)}, {u.years} yr
              </li>
            ))}
          </ul>
        )}
      </form>
    </section>
  )
}
