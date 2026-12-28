import { useState } from 'react'
import { Button, EmptyState, ErrorState, Field } from '../components/ui'
import { PreferencesSkeleton } from '../components/Skeleton'
import { useFacilityChoice } from '../lib/useFacilityChoice'
import { useEscalation, useSaveEscalation } from '../lib/queries'
import {
  describeTiming,
  ESCALATION_ACTIONS,
  toDraft,
  toSave,
  type StepDraft,
} from '../lib/escalation'
import type { EscalationPolicy } from '../lib/api'

/** The plan a facility's open shifts climb when nobody takes them: who is offered the shift next, and when it gets a bigger incentive. */
export default function EscalationSettings() {
  const { facilityId, own, facilities, chosen, setChosen } = useFacilityChoice()
  const policy = useEscalation(facilityId)

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Escalation plan</h1>
          <p>
            What happens to a shift nobody has taken. Each step runs once, in order, on the shifts
            that are still open.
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
      {!facilityId && <EmptyState>Choose a facility to set its plan.</EmptyState>}
      {facilityId && policy.isPending && <PreferencesSkeleton />}
      {facilityId && policy.isError && (
        <ErrorState error={policy.error} retry={() => void policy.refetch()} />
      )}
      {facilityId && policy.data && (
        <PlanEditor key={facilityId} facilityId={facilityId} policy={policy.data} />
      )}
    </>
  )
}

function PlanEditor({ facilityId, policy }: { facilityId: string; policy: EscalationPolicy }) {
  const save = useSaveEscalation()
  const [enabled, setEnabled] = useState(policy.isEnabled)
  const [cap, setCap] = useState(String(policy.incentiveCap))
  const [steps, setSteps] = useState<StepDraft[]>(policy.steps.map(toDraft))
  const [saved, setSaved] = useState(false)

  const change = (index: number, patch: Partial<StepDraft>) => {
    setSaved(false)
    setSteps(steps.map((s, i) => (i === index ? { ...s, ...patch } : s)))
  }
  const move = (index: number, by: -1 | 1) => {
    const target = index + by
    if (target < 0 || target >= steps.length) return
    const next = [...steps]
    ;[next[index], next[target]] = [next[target], next[index]]
    setSaved(false)
    setSteps(next)
  }
  const unused = ESCALATION_ACTIONS.filter((a) => !steps.some((s) => s.action === a.action))
  const submit = () =>
    save.mutate(
      { facilityId, body: toSave(steps, enabled, Number(cap) || 0) },
      { onSuccess: () => setSaved(true) },
    )

  return (
    <section className="panel" aria-labelledby="plan-title">
      <div className="panel-head">
        <h2 id="plan-title">Steps</h2>
        <label className="check">
          <input
            type="checkbox"
            checked={enabled}
            onChange={(e) => {
              setSaved(false)
              setEnabled(e.target.checked)
            }}
          />
          Run this plan on my open shifts
        </label>
      </div>
      <div className="panel-body stack">
        {!enabled && (
          <p className="muted">
            The plan is off, so a new shift is offered to every eligible clinician at once.
          </p>
        )}
        <ol className="plan-steps">
          {steps.map((step, index) => {
            const info = ESCALATION_ACTIONS.find((a) => a.action === step.action)!
            const choices = ESCALATION_ACTIONS.filter(
              (a) => a.action === step.action || unused.includes(a),
            )
            return (
              <li key={step.action} className="plan-step">
                <div className="plan-step-head">
                  <span className="count">{index + 1}</span>
                  <Field label="Then">
                    {(id) => (
                      <select
                        id={id}
                        value={step.action}
                        onChange={(e) =>
                          change(index, { action: e.target.value as StepDraft['action'] })
                        }
                      >
                        {choices.map((a) => (
                          <option key={a.action} value={a.action}>
                            {a.label}
                          </option>
                        ))}
                      </select>
                    )}
                  </Field>
                  <div className="row">
                    <Button
                      className="btn-sm"
                      aria-label={`Move step ${index + 1} up`}
                      disabled={index === 0}
                      onClick={() => move(index, -1)}
                    >
                      Up
                    </Button>
                    <Button
                      className="btn-sm"
                      aria-label={`Move step ${index + 1} down`}
                      disabled={index === steps.length - 1}
                      onClick={() => move(index, 1)}
                    >
                      Down
                    </Button>
                    <Button
                      className="btn-sm"
                      aria-label={`Remove step ${index + 1}`}
                      onClick={() => {
                        setSaved(false)
                        setSteps(steps.filter((_, i) => i !== index))
                      }}
                    >
                      Remove
                    </Button>
                  </div>
                </div>
                <div className="plan-step-fields">
                  <Field label="Hours after posting" hint="Leave empty for none">
                    {(id) => (
                      <input
                        id={id}
                        type="number"
                        min={0}
                        step={0.5}
                        value={step.afterPostHours}
                        onChange={(e) => change(index, { afterPostHours: e.target.value })}
                      />
                    )}
                  </Field>
                  <Field label="Hours before it starts" hint="Leave empty for none">
                    {(id) => (
                      <input
                        id={id}
                        type="number"
                        min={0}
                        step={0.5}
                        value={step.beforeStartHours}
                        onChange={(e) => change(index, { beforeStartHours: e.target.value })}
                      />
                    )}
                  </Field>
                  {info.amountLabel && (
                    <Field label={info.amountLabel}>
                      {(id) => (
                        <input
                          id={id}
                          type="number"
                          min={1}
                          value={step.amount}
                          onChange={(e) => change(index, { amount: e.target.value })}
                        />
                      )}
                    </Field>
                  )}
                </div>
                <p className="muted small">
                  Runs{' '}
                  {describeTiming(
                    step.afterPostHours === ''
                      ? null
                      : Math.round(Number(step.afterPostHours) * 60),
                    step.beforeStartHours === ''
                      ? null
                      : Math.round(Number(step.beforeStartHours) * 60),
                  )}
                  .
                </p>
              </li>
            )
          })}
        </ol>
        {unused.length > 0 && steps.length < ESCALATION_ACTIONS.length && (
          <div className="row">
            {unused.map((a) => (
              <Button
                key={a.action}
                className="btn-sm"
                onClick={() => {
                  setSaved(false)
                  setSteps([
                    ...steps,
                    {
                      action: a.action,
                      afterPostHours: '',
                      beforeStartHours: '6',
                      amount: a.amountLabel ? (a.action === 'AddIncentive' ? '25' : '50') : '',
                    },
                  ])
                }}
              >
                Add: {a.label.toLowerCase()}
              </Button>
            ))}
          </div>
        )}
        <Field
          label="Most an incentive can reach (dollars per shift)"
          hint="The plan never adds past this, counting any incentive you already put on the shift."
        >
          {(id) => (
            <input
              id={id}
              type="number"
              min={0}
              value={cap}
              onChange={(e) => {
                setSaved(false)
                setCap(e.target.value)
              }}
            />
          )}
        </Field>
        {save.error && <ErrorState error={save.error} />}
        <div className="row">
          <Button variant="primary" busy={save.isPending} onClick={submit}>
            Save plan
          </Button>
          {saved && <span role="status">Saved.</span>}
        </div>
      </div>
    </section>
  )
}
