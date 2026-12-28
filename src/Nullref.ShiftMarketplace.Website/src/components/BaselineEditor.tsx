import { useState } from 'react'
import { Button, ConfirmDialog, EmptyState, ErrorState, Field } from './ui'
import { DISCIPLINES, formatDate, formatMoney, humanize, todayIso } from '../lib/format'
import { useBaselines, useDeleteBaseline, useSaveBaseline } from '../lib/queries'
import type { Baseline, Discipline } from '../lib/api'

/**
 * What the facility says its alternative costs per hour, by role, from a date (an agency rate or the overtime rate). Savings on the facility's Value page
 * are measured against this; nothing is guessed when a role has none.
 */
export function BaselineEditor({ facilityId }: { facilityId: string }) {
  const baselines = useBaselines(facilityId)
  const save = useSaveBaseline()
  const remove = useDeleteBaseline()
  const [discipline, setDiscipline] = useState<Discipline>('RegisteredNurse')
  const [from, setFrom] = useState(todayIso().slice(0, 8) + '01')
  const [cost, setCost] = useState('')
  const [label, setLabel] = useState('Agency rate')
  const [pending, setPending] = useState<Baseline | null>(null)
  const costNumber = Number(cost)
  const ready = cost !== '' && costNumber > 0 && label.trim().length > 0 && !!from

  return (
    <section className="panel" aria-labelledby="baseline-title">
      <div className="panel-head">
        <div>
          <h2 id="baseline-title">Savings baseline</h2>
          <p>
            What the same hour would cost without Shift Marketplace. A new figure for the same role
            applies from its date; earlier shifts keep the earlier figure.
          </p>
        </div>
      </div>
      <div className="panel-body">
        <div className="form-grid">
          <Field label="Role">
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
          <Field label="From">
            {(id) => (
              <input id={id} type="date" value={from} onChange={(e) => setFrom(e.target.value)} />
            )}
          </Field>
          <Field label="Cost per hour (USD)">
            {(id) => (
              <input
                id={id}
                type="number"
                min={0}
                step="0.5"
                value={cost}
                onChange={(e) => setCost(e.target.value)}
              />
            )}
          </Field>
          <Field label="What it is" hint="For example Agency rate or Overtime">
            {(id) => (
              <input
                id={id}
                value={label}
                maxLength={60}
                onChange={(e) => setLabel(e.target.value)}
              />
            )}
          </Field>
        </div>
        {save.error && <ErrorState error={save.error} />}
        <div className="form-actions">
          <Button
            variant="primary"
            disabled={!ready}
            busy={save.isPending}
            onClick={() =>
              save.mutate(
                {
                  facilityId,
                  body: {
                    discipline,
                    effectiveFrom: from,
                    hourlyCost: costNumber,
                    label: label.trim(),
                  },
                },
                { onSuccess: () => setCost('') },
              )
            }
          >
            Save baseline
          </Button>
        </div>
      </div>
      {baselines.isError ? (
        <ErrorState error={baselines.error} retry={() => void baselines.refetch()} />
      ) : baselines.isPending ? null : baselines.data.length === 0 ? (
        <EmptyState>No baseline yet, so no savings are shown for this facility.</EmptyState>
      ) : (
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th scope="col">Role</th>
                <th scope="col">From</th>
                <th scope="col">What it is</th>
                <th scope="col" className="num">
                  Per hour
                </th>
                <th scope="col">
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {baselines.data.map((b) => (
                <tr key={b.baselineId}>
                  <td className="strong">{humanize(b.discipline)}</td>
                  <td>{formatDate(b.effectiveFrom)}</td>
                  <td>{b.label}</td>
                  <td className="num">{formatMoney(b.hourlyCost)}</td>
                  <td className="num">
                    <Button className="btn-sm" onClick={() => setPending(b)}>
                      Remove
                    </Button>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <ConfirmDialog
        open={!!pending}
        title="Remove this baseline?"
        consequence={
          <p>
            {pending &&
              `Savings for ${humanize(pending.discipline)} shifts from ${formatDate(pending.effectiveFrom)} will be measured against the earlier baseline, or not shown if there is none.`}
          </p>
        }
        confirmLabel="Remove baseline"
        danger
        busy={remove.isPending}
        onConfirm={() =>
          pending &&
          remove.mutate(
            { facilityId, id: pending.baselineId },
            { onSuccess: () => setPending(null) },
          )
        }
        onCancel={() => setPending(null)}
      />
    </section>
  )
}
