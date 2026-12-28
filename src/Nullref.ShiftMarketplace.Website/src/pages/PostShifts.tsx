import { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { RecommendationNote } from '../components/RecommendedIncentive'
import type { BudgetCheck, Discipline } from '../lib/api'
import { useAuth } from '../auth/auth'
import { Button, ErrorState, Field } from '../components/ui'
import { PostShiftsSkeleton } from '../components/Skeleton'
import {
  addDays,
  formatDay,
  formatDateTime,
  formatMoney,
  formatTime,
  humanize,
  toApiLocal,
  todayIso,
  zoneAbbreviation,
  DISCIPLINES,
} from '../lib/format'
import {
  useBudgetCheck,
  useIncentiveRecommendation,
  useCreateShift,
  useCreateShiftsBulk,
  useFacilities,
  useUnits,
} from '../lib/queries'

/** Post one shift, or a week of them from the grid. Rates come from the rate card; a facility can only add a visible incentive. */
export default function PostShifts() {
  const { user } = useAuth()
  const facilities = useFacilities()
  const [facilityChoice, setFacilityChoice] = useState('')
  const facilityId = user?.facilityId ?? facilityChoice
  const units = useUnits(facilityId || undefined)
  const create = useCreateShift()
  const bulk = useCreateShiftsBulk()

  // "Post from forecast" opens this page with the days, hours and headcount filled in; the manager still edits and posts.
  const [params] = useSearchParams()
  const forecastDays = (params.get('days') ?? '')
    .split(',')
    .filter((d) => /^\d{4}-\d{2}-\d{2}$/.test(d))
  const forecastUnitType = params.get('unitType')
  const [mode, setMode] = useState<'single' | 'week'>('week')
  const [unitId, setUnitId] = useState('')
  const [discipline, setDiscipline] = useState<Discipline>('RegisteredNurse')
  const [start, setStart] = useState('')
  const [end, setEnd] = useState('')
  const [days, setDays] = useState<string[]>(forecastDays)
  const [startTime, setStartTime] = useState(params.get('from') ?? '07:00')
  const [endTime, setEndTime] = useState(params.get('to') ?? '19:00')
  const [positions, setPositions] = useState(Math.max(1, Number(params.get('positions')) || 1))
  const [incentive, setIncentive] = useState(0)
  const [note, setNote] = useState('')
  const [post, setPost] = useState(true)
  const [done, setDone] = useState<string | null>(null)

  if (facilities.isPending) return <PostShiftsSkeleton />
  if (facilities.isError) return <ErrorState error={facilities.error} />
  const unit =
    unitId ||
    units.data?.find((u) => u.unitType === forecastUnitType && u.isActive)?.facilityUnitId ||
    units.data?.[0]?.facilityUnitId ||
    ''
  const error = create.error ?? bulk.error
  const next14 = [
    ...new Set([
      ...Array.from({ length: 14 }, (_, i) => addDays(todayIso(), i + 1)),
      ...forecastDays.filter((d) => d > todayIso()),
    ]),
  ].sort()
  const common = {
    facilityId,
    facilityUnitId: unit,
    discipline,
    unpaidBreakMinutes: 30,
    minimumUnitExperienceYears: 0,
    incentiveAmount: incentive,
    incentiveNote: incentive > 0 ? note : undefined,
    post,
  }
  const facility = facilities.data.find((f) => f.facilityId === facilityId)
  const unitName = units.data?.find((u) => u.facilityUnitId === unit)?.name
  const shiftCount = mode === 'single' ? (start && end ? 1 : 0) : days.length * positions
  const zoneDate = mode === 'single' ? start.slice(0, 10) : [...days].sort()[0]
  const zone = facility && zoneDate ? zoneAbbreviation(facility.timeZoneId, zoneDate) : undefined
  const timeRange =
    mode === 'single'
      ? start && end
        ? `${formatDateTime(toApiLocal(start))} to ${formatDateTime(toApiLocal(end))}`
        : undefined
      : `${formatTime(`2000-01-01T${startTime}`)} to ${formatTime(`2000-01-01T${endTime}`)}${endTime <= startTime ? ' (next morning)' : ''}`
  const ready = !!facilityId && !!unit && (incentive === 0 || note.trim().length > 0)
  // The warning is only a heads-up: it never disables Post. It asks again whenever the shift changes.
  const firstDay = mode === 'single' ? start.slice(0, 10) : [...days].sort()[0]
  const checkStart = mode === 'single' ? start : firstDay ? `${firstDay}T${startTime}` : ''
  const checkEnd =
    mode === 'single'
      ? end
      : firstDay
        ? `${endTime <= startTime ? addDays(firstDay, 1) : firstDay}T${endTime}`
        : ''
  const checking = post && !!unit && !!checkStart && !!checkEnd && shiftCount > 0
  const budgetCheck = {
    facilityUnitId: unit,
    discipline,
    start: checkStart ? toApiLocal(checkStart) : undefined,
    end: checkEnd ? toApiLocal(checkEnd) : undefined,
    unpaidBreakMinutes: 30,
    incentiveAmount: incentive,
    shifts: Math.max(1, shiftCount),
  }

  const submit = () => {
    setDone(null)
    if (mode === 'single')
      create.mutate(
        { ...common, start: toApiLocal(start), end: toApiLocal(end) },
        { onSuccess: () => setDone('Shift posted.') },
      )
    else
      bulk.mutate(
        { ...common, days, startTime: `${startTime}:00`, endTime: `${endTime}:00`, positions },
        { onSuccess: (r) => setDone(`${r.length} shifts posted.`) },
      )
  }

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Post shifts</h1>
          <p>Times are the facility&apos;s own local time</p>
        </div>
      </div>
      <div className="detail-grid">
        <div className="detail-main">
          <section className="panel" aria-labelledby="where-title">
            <div className="panel-head">
              <h2 id="where-title">Where and who</h2>
            </div>
            <div className="panel-body">
              {!user?.facilityId && (
                <div className="form-grid">
                  <Field label="Facility">
                    {(id) => (
                      <select
                        id={id}
                        value={facilityChoice}
                        onChange={(e) => setFacilityChoice(e.target.value)}
                      >
                        <option value="">Choose a facility</option>
                        {facilities.data.map((f) => (
                          <option key={f.facilityId} value={f.facilityId}>
                            {f.name}
                          </option>
                        ))}
                      </select>
                    )}
                  </Field>
                </div>
              )}
              <div className="form-grid">
                <Field label="Unit">
                  {(id) => (
                    <select id={id} value={unit} onChange={(e) => setUnitId(e.target.value)}>
                      {(units.data ?? []).map((u) => (
                        <option key={u.facilityUnitId} value={u.facilityUnitId}>
                          {u.name}
                        </option>
                      ))}
                    </select>
                  )}
                </Field>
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
              </div>
            </div>
          </section>

          <section className="panel" aria-labelledby="when-title">
            <div className="panel-head">
              <h2 id="when-title">When</h2>
              <div className="segmented" role="group" aria-label="What to post">
                <button
                  type="button"
                  aria-pressed={mode === 'single'}
                  onClick={() => setMode('single')}
                >
                  One shift
                </button>
                <button
                  type="button"
                  aria-pressed={mode === 'week'}
                  onClick={() => setMode('week')}
                >
                  A week of shifts
                </button>
              </div>
            </div>
            <div className="panel-body">
              {mode === 'single' ? (
                <div className="form-grid">
                  <Field label="Starts" hint="The facility's own local time">
                    {(id) => (
                      <input
                        id={id}
                        type="datetime-local"
                        value={start}
                        onChange={(e) => setStart(e.target.value)}
                      />
                    )}
                  </Field>
                  <Field label="Ends">
                    {(id) => (
                      <input
                        id={id}
                        type="datetime-local"
                        value={end}
                        onChange={(e) => setEnd(e.target.value)}
                      />
                    )}
                  </Field>
                </div>
              ) : (
                <>
                  <fieldset className="day-picker">
                    <legend>Days</legend>
                    <div className="chips">
                      {next14.map((d) => (
                        <button
                          key={d}
                          type="button"
                          className="chip"
                          aria-pressed={days.includes(d)}
                          onClick={() =>
                            setDays(days.includes(d) ? days.filter((x) => x !== d) : [...days, d])
                          }
                        >
                          {formatDay(d)}
                        </button>
                      ))}
                    </div>
                  </fieldset>
                  <div className="form-grid">
                    <Field label="Starts">
                      {(id) => (
                        <input
                          id={id}
                          type="time"
                          value={startTime}
                          onChange={(e) => setStartTime(e.target.value)}
                        />
                      )}
                    </Field>
                    <Field label="Ends" hint="An end before the start means the next morning">
                      {(id) => (
                        <input
                          id={id}
                          type="time"
                          value={endTime}
                          onChange={(e) => setEndTime(e.target.value)}
                        />
                      )}
                    </Field>
                    <Field label="Positions per day">
                      {(id) => (
                        <input
                          id={id}
                          type="number"
                          min={1}
                          max={20}
                          value={positions}
                          onChange={(e) => setPositions(Number(e.target.value))}
                        />
                      )}
                    </Field>
                  </div>
                </>
              )}
            </div>
          </section>

          <section className="panel" aria-labelledby="pay-title">
            <div className="panel-head">
              <h2 id="pay-title">Pay and posting</h2>
            </div>
            <div className="panel-body">
              <div className="form-grid">
                <Field
                  label="Incentive (optional)"
                  hint="A separate, visible line; the base rate never changes"
                >
                  {(id) => (
                    <input
                      id={id}
                      type="number"
                      min={0}
                      step="1"
                      value={incentive}
                      onChange={(e) => setIncentive(Number(e.target.value))}
                    />
                  )}
                </Field>
                {incentive > 0 && (
                  <Field label="What is the incentive for?">
                    {(id) => (
                      <input
                        id={id}
                        value={note}
                        maxLength={300}
                        onChange={(e) => setNote(e.target.value)}
                      />
                    )}
                  </Field>
                )}
              </div>
              {checking && (
                <RecommendedIncentive
                  facilityId={facilityId}
                  discipline={discipline}
                  start={toApiLocal(checkStart)}
                  current={incentive}
                  firstOfMany={mode === 'week' && shiftCount > 1}
                  onApply={(amount) => {
                    setIncentive(amount)
                    if (amount > 0 && !note.trim()) setNote('Added to help fill this shift')
                  }}
                />
              )}
              <label className="inline-check">
                <input type="checkbox" checked={post} onChange={(e) => setPost(e.target.checked)} />{' '}
                Open to clinicians now (otherwise keep as drafts)
              </label>
            </div>
            {(error || done) && (
              <div className="panel-body">
                {error && <ErrorState error={error} />}
                {done && <p role="status">{done}</p>}
              </div>
            )}
            <div className="form-actions">
              <Button
                variant="primary"
                disabled={!ready || (mode === 'week' ? days.length === 0 : !start || !end)}
                busy={create.isPending || bulk.isPending}
                onClick={submit}
              >
                Post
              </Button>
            </div>
          </section>
        </div>

        <div className="detail-aside">
          <section className="panel" aria-labelledby="summary-title">
            <div className="panel-head">
              <h2 id="summary-title">Summary</h2>
            </div>
            <dl className="facts">
              <div>
                <dt>Facility</dt>
                <dd>{facility?.name ?? '-'}</dd>
              </div>
              <div>
                <dt>Unit</dt>
                <dd>{unitName ?? '-'}</dd>
              </div>
              <div>
                <dt>Role</dt>
                <dd>{humanize(discipline)}</dd>
              </div>
              <div>
                <dt>Shifts to create</dt>
                <dd>{shiftCount}</dd>
              </div>
              <div>
                <dt>Time</dt>
                <dd>{timeRange ? `${timeRange}${zone ? ` ${zone}` : ''}` : '-'}</dd>
              </div>
              <div>
                <dt>Incentive</dt>
                <dd>{incentive > 0 ? formatMoney(incentive) : 'None'}</dd>
              </div>
              <div>
                <dt>Status</dt>
                <dd>{post ? 'Open to clinicians' : 'Draft'}</dd>
              </div>
            </dl>
            {checking && <BudgetWarningNote facilityId={facilityId} check={budgetCheck} />}
          </section>
        </div>
      </div>
    </>
  )
}

/** Fetches the recommendation for the shift being posted and shows it. */
function RecommendedIncentive({
  facilityId,
  discipline,
  start,
  current,
  firstOfMany,
  onApply,
}: {
  facilityId: string
  discipline: Discipline
  start: string
  current: number
  firstOfMany: boolean
  onApply: (amount: number) => void
}) {
  const rec = useIncentiveRecommendation(facilityId, { discipline, start }, true)
  if (!rec.data) return null
  return (
    <RecommendationNote
      recommendation={rec.data}
      current={current}
      firstOfMany={firstOfMany}
      onApply={onApply}
    />
  )
}

/** Warns, never blocks: the unit's budget for the month, what is already posted, what this adds and where that leaves it. */
function BudgetWarningNote({ facilityId, check }: { facilityId: string; check: BudgetCheck }) {
  const budget = useBudgetCheck(facilityId, check, true)
  if (!budget.data?.hasBudget || !budget.data.wouldExceed) return null
  return (
    <div className="budget-warning" role="status">
      <strong>This would put {budget.data.unitName} over its budget.</strong> The{' '}
      {budget.data.month.slice(0, 7)} budget is {formatMoney(budget.data.budget)}; shifts already
      posted come to {formatMoney(budget.data.projected)}, and this adds{' '}
      {formatMoney(budget.data.thisPost)}, making {formatMoney(budget.data.after)}. You can still
      post.
    </div>
  )
}
