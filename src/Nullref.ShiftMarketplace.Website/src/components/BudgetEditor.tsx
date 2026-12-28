import { useState } from 'react'
import { Button, ConfirmDialog, EmptyState, ErrorState, Field } from './ui'
import { formatMoney, todayIso } from '../lib/format'
import { currentMonthInput, monthStart } from '../lib/value'
import { useBudgets, useDeleteBudget, useSaveBudget, useUnits } from '../lib/queries'
import type { Budget } from '../lib/api'

/** A facility's monthly budgets for a year: one row per unit (or the whole facility) and month, set and removed here. */
export function BudgetEditor({ facilityId }: { facilityId: string }) {
  const units = useUnits(facilityId)
  const save = useSaveBudget()
  const remove = useDeleteBudget()
  const [unitId, setUnitId] = useState('')
  const [month, setMonth] = useState(currentMonthInput(todayIso()))
  const year = Number(month.slice(0, 4)) || Number(todayIso().slice(0, 4))
  const budgets = useBudgets(facilityId, year)
  const shown = budgets.data?.filter((b) => b.month.slice(0, 7) === month) ?? []
  const [amount, setAmount] = useState('')
  const [pending, setPending] = useState<Budget | null>(null)

  const amountNumber = Number(amount)
  const ready = amount !== '' && Number.isFinite(amountNumber) && amountNumber >= 0 && !!month

  return (
    <section className="panel" aria-labelledby="budget-title">
      <div className="panel-head">
        <div>
          <h2 id="budget-title">Monthly budgets</h2>
          <p>
            Budgets for the month chosen below. Spend means bill rate times hours, incentives and
            cancellation fees.
          </p>
        </div>
      </div>
      <div className="panel-body">
        <div className="form-grid">
          <Field label="Unit">
            {(id) => (
              <select id={id} value={unitId} onChange={(e) => setUnitId(e.target.value)}>
                <option value="">Whole facility</option>
                {units.data?.map((u) => (
                  <option key={u.facilityUnitId} value={u.facilityUnitId}>
                    {u.name}
                  </option>
                ))}
              </select>
            )}
          </Field>
          <Field label="Month">
            {(id) => (
              <input
                id={id}
                type="month"
                value={month}
                onChange={(e) => setMonth(e.target.value)}
              />
            )}
          </Field>
          <Field label="Budget (USD)">
            {(id) => (
              <input
                id={id}
                type="number"
                min={0}
                step="100"
                value={amount}
                onChange={(e) => setAmount(e.target.value)}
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
                    facilityUnitId: unitId || undefined,
                    month: monthStart(month),
                    amount: amountNumber,
                  },
                },
                { onSuccess: () => setAmount('') },
              )
            }
          >
            Save budget
          </Button>
        </div>
      </div>
      {budgets.isError ? (
        <ErrorState error={budgets.error} retry={() => void budgets.refetch()} />
      ) : budgets.isPending ? null : shown.length === 0 ? (
        <EmptyState>No budgets set for {month}.</EmptyState>
      ) : (
        <div className="table-wrap">
          <table className="data-table">
            <thead>
              <tr>
                <th scope="col">Month</th>
                <th scope="col">Unit</th>
                <th scope="col" className="num">
                  Budget
                </th>
                <th scope="col">
                  <span className="sr-only">Actions</span>
                </th>
              </tr>
            </thead>
            <tbody>
              {shown.map((b) => (
                <tr key={b.budgetId}>
                  <td>{b.month.slice(0, 7)}</td>
                  <td className="strong">{b.unitName ?? 'Whole facility'}</td>
                  <td className="num">{formatMoney(b.amount)}</td>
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
        title="Remove this budget?"
        consequence={
          <p>
            {pending &&
              `${pending.unitName ?? 'The whole facility'} will have no budget for ${pending.month.slice(0, 7)}`}
            ; its spend meter and the warning before posting stop showing for that month.
          </p>
        }
        confirmLabel="Remove budget"
        danger
        busy={remove.isPending}
        onConfirm={() =>
          pending &&
          remove.mutate({ facilityId, id: pending.budgetId }, { onSuccess: () => setPending(null) })
        }
        onCancel={() => setPending(null)}
      />
    </section>
  )
}
