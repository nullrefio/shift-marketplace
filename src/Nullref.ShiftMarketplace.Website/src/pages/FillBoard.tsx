import { OrientationBadge } from '../components/ArrivalDetails'
import { ThreadToggle } from '../components/ShiftThread'
import { useState } from 'react'
import type { MouseEvent, ReactNode } from 'react'
import { Link } from 'react-router-dom'
import { MAX_PAGE_SIZE } from '../lib/api'
import type { CancellationReason, Shift } from '../lib/api'
import { useAuth } from '../auth/auth'
import {
  Button,
  ConfirmDialog,
  EmptyState,
  ErrorState,
  Field,
  PartialListNote,
} from '../components/ui'
import { BoardSkeleton, FieldSkeleton } from '../components/Skeleton'
import { Avatar } from '../components/Avatar'
import { ShiftWhen } from '../components/ShiftSummary'
import { StatusBadge } from '../components/StatusBadge'
import {
  addDays,
  formatDay,
  formatMoney,
  formatTime,
  humanize,
  todayIso,
  zoneAbbreviation,
} from '../lib/format'
import { SwapApprovals } from '../components/SwapBoard'
import {
  useApproveSwap,
  useCancelShift,
  useDeclineSwap,
  useSwapApprovals,
  useAddIncentive,
  useFacilities,
  usePostShift,
  useRateBooking,
  useShifts,
  useSignOffs,
} from '../lib/queries'

/** Cards shown per column before "Show more". */
const COLUMN_SIZE = 6

const pending = (s: Shift) => s.pendingRequestCount ?? 0

const COLUMNS: { key: string; title: string; hint: string; match: (s: Shift) => boolean }[] = [
  {
    key: 'unfilled',
    title: 'Unfilled',
    hint: 'started unfilled',
    match: (s) => s.status === 'Unfilled',
  },
  {
    key: 'open',
    title: 'Open',
    hint: 'no requests yet',
    match: (s) => s.status === 'Open' && pending(s) === 0,
  },
  {
    key: 'requested',
    title: 'Requested',
    hint: 'awaiting you',
    match: (s) => s.status === 'Open' && pending(s) > 0,
  },
  {
    key: 'filled',
    title: 'Filled',
    hint: 'booked',
    match: (s) => s.status === 'Filled' || s.status === 'InProgress',
  },
  { key: 'done', title: 'Done', hint: 'worked', match: (s) => s.status === 'Completed' },
]

const EMPTY: Record<string, string> = {
  unfilled: 'Nothing went unfilled.',
  open: 'No open shifts without requests.',
  requested: 'No pending requests. Clinician requests land here for you to accept.',
  filled: 'Nothing booked yet.',
  done: 'No worked shifts in this window.',
}

/** The fill board: open, requested, filled, unfilled. A facility user sees only their own facility; agency staff choose one. */
export default function FillBoard() {
  const { user } = useAuth()
  const facilities = useFacilities()
  const [choice, setChoice] = useState('')
  const facilityId = user?.facilityId ?? choice
  const shifts = useShifts(
    {
      facilityId,
      from: addDays(todayIso(), -14),
      to: addDays(todayIso(), 14),
      pageSize: MAX_PAGE_SIZE,
    },
    !!facilityId,
  )
  const post = usePostShift()
  const cancel = useCancelShift()
  const incentive = useAddIncentive()
  const rate = useRateBooking()
  const swapApprovals = useSwapApprovals(!!facilityId)
  const signOffs = useSignOffs(false)
  const approveSwap = useApproveSwap()
  const declineSwap = useDeclineSwap()
  const [search, setSearch] = useState('')
  const [expanded, setExpanded] = useState<Record<string, boolean>>({})
  const [cancelling, setCancelling] = useState<Shift | null>(null)
  const [boosting, setBoosting] = useState<Shift | null>(null)
  const [rating, setRating] = useState<Shift | null>(null)
  const [amount, setAmount] = useState(15)
  const [why, setWhy] = useState('Hard to fill')
  const [stars, setStars] = useState(5)

  const error =
    post.error ??
    cancel.error ??
    incentive.error ??
    rate.error ??
    approveSwap.error ??
    declineSwap.error
  const reason: CancellationReason = 'FacilityCensusLow'
  const facilityName =
    facilities.data?.find((f) => f.facilityId === facilityId)?.name ??
    shifts.data?.items[0]?.facilityName
  const visible = (shifts.data?.items ?? []).filter((s) => matches(s, search))
  const waitingSignOffs = (signOffs.data ?? []).filter((x) => x.facilityId === facilityId).length
  const waitingSwaps = (swapApprovals.data ?? []).filter((x) => x.facilityName === facilityName)
  const sidelined = visible.filter((s) => s.status === 'Cancelled' || s.status === 'Draft')

  const actions = (s: Shift) => ({
    boost: () => setBoosting(s),
    cancel: () => setCancelling(s),
    rate: () => {
      setStars(5)
      setRating(s)
    },
  })

  return (
    <>
      <div className="page-head">
        <div>
          <div className="page-eyebrow">Fill board</div>
          <h1>{facilityName ?? 'Choose a facility'}</h1>
          <p>The last two weeks and the next two</p>
        </div>
        <div className="page-tools">
          {!user?.facilityId &&
            (facilities.isPending ? (
              <FieldSkeleton label="Loading facilities" />
            ) : (
              <Field label="Facility">
                {(id) => (
                  <select id={id} value={choice} onChange={(e) => setChoice(e.target.value)}>
                    <option value="">Choose a facility</option>
                    {(facilities.data ?? []).map((f) => (
                      <option key={f.facilityId} value={f.facilityId}>
                        {f.name}
                      </option>
                    ))}
                  </select>
                )}
              </Field>
            ))}
          {shifts.data && shifts.data.items.length > 0 && (
            <Field label="Search">
              {(id) => (
                <input
                  id={id}
                  type="search"
                  placeholder="Unit, role or clinician"
                  value={search}
                  onChange={(e) => setSearch(e.target.value)}
                />
              )}
            </Field>
          )}
          <Link to="/post" className="btn btn-primary">
            Post shifts
          </Link>
        </div>
      </div>

      {error && <ErrorState error={error} />}
      {waitingSignOffs > 0 && (
        <p className="notice">
          <strong>{waitingSignOffs}</strong> worked{' '}
          {waitingSignOffs === 1 ? 'shift needs' : 'shifts need'} their hours signed off.{' '}
          <Link to="/sign-off">Sign off hours</Link>
        </p>
      )}
      {waitingSwaps.length > 0 && (
        <section className="panel" aria-labelledby="swap-approvals">
          <div className="panel-head">
            <div>
              <h2 id="swap-approvals">Swaps waiting for you</h2>
              <p>
                A booked clinician wants to hand a shift to a colleague. The shift stays with the
                first clinician until you approve.
              </p>
            </div>
            <span className="count">{waitingSwaps.length}</span>
          </div>
          <SwapApprovals
            swaps={waitingSwaps}
            busy={approveSwap.isPending || declineSwap.isPending}
            onApprove={(id) => approveSwap.mutate(id)}
            onDecline={(id) => declineSwap.mutate(id)}
          />
        </section>
      )}
      {facilityId && shifts.isPending && <BoardSkeleton />}
      {shifts.isError && <ErrorState error={shifts.error} retry={() => void shifts.refetch()} />}
      {shifts.data && shifts.data.items.length === 0 && (
        <EmptyState>No shifts in the last or next two weeks.</EmptyState>
      )}
      {shifts.data && shifts.data.items.length > 0 && (
        <>
          <PartialListNote shown={shifts.data.items.length} total={shifts.data.totalItems} />
          <Summary shifts={shifts.data.items} />
          <div className="board-wrap">
            <div className="board">
              {COLUMNS.map((col) => {
                const items = visible.filter(col.match)
                const open = expanded[col.key] ?? false
                const shown = open ? items : items.slice(0, COLUMN_SIZE)
                return (
                  <section key={col.key} className="board-col" aria-labelledby={`col-${col.key}`}>
                    <header className="board-col-head">
                      <span className={`dot dot-${col.key}`} aria-hidden="true" />
                      <h2 id={`col-${col.key}`}>
                        {col.title} <span className="sr-only">({items.length})</span>
                      </h2>
                      <span className="count" aria-hidden="true">
                        {items.length}
                      </span>
                      <span className="muted">{col.hint}</span>
                    </header>
                    {items.length === 0 && (
                      <div className="board-empty">{search ? 'No matches.' : EMPTY[col.key]}</div>
                    )}
                    {shown.map((s) => (
                      <ShiftCard key={s.shiftId} shift={s} {...actions(s)} />
                    ))}
                    {items.length > COLUMN_SIZE && (
                      <button
                        type="button"
                        className="board-more"
                        aria-expanded={open}
                        onClick={() => setExpanded({ ...expanded, [col.key]: !open })}
                      >
                        {open ? 'Show fewer' : `Show ${items.length - COLUMN_SIZE} more`}
                      </button>
                    )}
                  </section>
                )
              })}
            </div>
          </div>
          {sidelined.length > 0 && (
            <section className="panel" aria-labelledby="sidelined-title">
              <div className="panel-head">
                <div className="row">
                  <h2 id="sidelined-title">Cancelled and drafts</h2>
                  <span className="count">{sidelined.length}</span>
                </div>
              </div>
              <div className="table-wrap">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th scope="col">When</th>
                      <th scope="col">Unit</th>
                      <th scope="col">Role</th>
                      <th scope="col">Status</th>
                      <th scope="col">
                        <span className="sr-only">Actions</span>
                      </th>
                    </tr>
                  </thead>
                  <tbody>
                    {sidelined.map((s) => (
                      <tr key={s.shiftId}>
                        <td className="nowrap">
                          <ShiftWhen shift={s} />
                        </td>
                        <td>{s.unitName}</td>
                        <td>{humanize(s.discipline)}</td>
                        <td>
                          <StatusBadge status={s.status} />
                        </td>
                        <td className="num nowrap">
                          {s.status === 'Draft' && (
                            <div className="row row-end">
                              <Button
                                variant="primary"
                                className="btn-sm"
                                onClick={() => post.mutate(s.shiftId)}
                              >
                                Post
                              </Button>
                              <Button className="btn-sm" onClick={() => setCancelling(s)}>
                                Cancel
                              </Button>
                            </div>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </section>
          )}
        </>
      )}

      <ConfirmDialog
        open={cancelling !== null}
        title="Cancel this shift?"
        consequence={
          <p>
            {cancelling?.status === 'Filled'
              ? 'A clinician is booked. Cancelling inside your cancellation window adds the cancellation fee your agreement sets, and the clinician is told.'
              : 'Nobody is booked, so there is no fee. Clinicians who asked are told it was cancelled.'}
          </p>
        }
        confirmLabel="Cancel the shift"
        danger
        busy={cancel.isPending}
        onCancel={() => setCancelling(null)}
        onConfirm={() => {
          if (cancelling)
            cancel.mutate(
              { id: cancelling.shiftId, reason },
              { onSettled: () => setCancelling(null) },
            )
        }}
      />
      <ConfirmDialog
        open={boosting !== null}
        title="Add an incentive?"
        consequence={
          <>
            <p>
              The incentive is a separate, visible line on the shift. The base rate does not change.
              Eligible clinicians are told again.
            </p>
            <Field label="Amount (USD)">
              {(id) => (
                <input
                  id={id}
                  type="number"
                  min={1}
                  value={amount}
                  onChange={(e) => setAmount(Number(e.target.value))}
                />
              )}
            </Field>
            <Field label="What is it for?">
              {(id) => (
                <input
                  id={id}
                  value={why}
                  maxLength={300}
                  onChange={(e) => setWhy(e.target.value)}
                />
              )}
            </Field>
          </>
        }
        confirmLabel="Add incentive"
        busy={incentive.isPending}
        onCancel={() => setBoosting(null)}
        onConfirm={() => {
          if (boosting)
            incentive.mutate(
              { id: boosting.shiftId, amount, note: why },
              { onSettled: () => setBoosting(null) },
            )
        }}
      />
      <ConfirmDialog
        open={rating !== null}
        title={`Rate ${rating?.bookedClinicianName ?? 'this clinician'}`}
        consequence={
          <>
            <p>
              The rating feeds the clinician&apos;s reliability score and who is offered your shifts
              first.
            </p>
            <Field label="Stars">
              {(id) => (
                <select id={id} value={stars} onChange={(e) => setStars(Number(e.target.value))}>
                  {[5, 4, 3, 2, 1].map((n) => (
                    <option key={n} value={n}>
                      {n} {n === 1 ? 'star' : 'stars'}
                    </option>
                  ))}
                </select>
              )}
            </Field>
          </>
        }
        confirmLabel="Save rating"
        busy={rate.isPending}
        onCancel={() => setRating(null)}
        onConfirm={() => {
          if (rating?.bookingId)
            rate.mutate({ id: rating.bookingId, stars }, { onSettled: () => setRating(null) })
        }}
      />
    </>
  )
}

/** Fill rate on the API's rule (filled, in progress or completed, over those plus unfilled) and what needs a decision. */
function Summary({ shifts }: { shifts: Shift[] }) {
  const count = (match: (s: Shift) => boolean) => shifts.filter(match).length
  const filled = count(
    (s) => s.status === 'Filled' || s.status === 'InProgress' || s.status === 'Completed',
  )
  const unfilled = count((s) => s.status === 'Unfilled')
  const settled = filled + unfilled
  const boosted = count((s) => s.status === 'Open' && s.incentiveAmount > 0)
  const requests = shifts.reduce((n, s) => n + (s.status === 'Open' ? pending(s) : 0), 0)
  return (
    <section className="strip" aria-label="Summary">
      <span>
        <strong>{settled === 0 ? '-' : `${Math.round((1000 * filled) / settled) / 10}%`}</strong>{' '}
        fill rate
      </span>
      <span>
        <strong>{count((s) => s.status !== 'Draft')}</strong> posted
      </span>
      <span>
        <strong>{requests}</strong> {requests === 1 ? 'request' : 'requests'} to review
      </span>
      <span>
        <strong>{boosted}</strong> open with an incentive
      </span>
      <span>
        <strong>{count((s) => s.status === 'Draft')}</strong> drafts not posted
      </span>
    </section>
  )
}

function ShiftCard({
  shift: s,
  boost,
  cancel,
  rate,
}: {
  shift: Shift
  boost: () => void
  cancel: () => void
  rate: () => void
}) {
  const menu: { label: string; run: () => void; danger?: boolean }[] = [
    ...(s.status === 'Open' ? [{ label: 'Add incentive', run: boost }] : []),
    ...(s.status === 'Open' || s.status === 'Filled'
      ? [{ label: 'Cancel shift', run: cancel, danger: true }]
      : []),
  ]
  let action: ReactNode = null
  if (s.status === 'Open')
    action = (
      <Link to={`/board/${s.shiftId}`} className="btn btn-sm">
        {pending(s) > 0
          ? `Review ${pending(s)} ${pending(s) === 1 ? 'request' : 'requests'}`
          : 'Who could work this'}
      </Link>
    )
  else if (s.status === 'Unfilled')
    action = (
      <Link to={`/board/${s.shiftId}`} className="btn btn-sm">
        Details
      </Link>
    )

  return (
    <article
      className="shift-card"
      aria-label={`${formatDay(s.start)}, ${s.unitName}, ${humanize(s.discipline)}`}
    >
      <div className="shift-card-head">
        <div>
          <div className="shift-card-day">{formatDay(s.start)}</div>
          <div className="shift-card-time">
            {formatTime(s.start)} - {formatTime(s.end)} {zoneAbbreviation(s.timeZoneId, s.start)}
          </div>
        </div>
        {menu.length > 0 && (
          <details className="menu">
            <summary aria-label="Shift actions">
              <svg
                width="16"
                height="16"
                viewBox="0 0 24 24"
                fill="currentColor"
                aria-hidden="true"
              >
                <circle cx="5" cy="12" r="1.7" />
                <circle cx="12" cy="12" r="1.7" />
                <circle cx="19" cy="12" r="1.7" />
              </svg>
            </summary>
            <div className="menu-list">
              {menu.map((m) => (
                <button
                  key={m.label}
                  type="button"
                  className={m.danger ? 'menu-danger' : undefined}
                  onClick={(e) => {
                    closeMenu(e)
                    m.run()
                  }}
                >
                  {m.label}
                </button>
              ))}
            </div>
          </details>
        )}
      </div>
      <div className="tags">
        <span className="tag">{s.unitName}</span>
        <span className="tag">{humanize(s.discipline)}</span>
        {s.incentiveAmount > 0 && (
          <span className="tag tag-success" title={s.incentiveNote ?? undefined}>
            +{formatMoney(s.incentiveAmount)} incentive
          </span>
        )}
        {s.status === 'InProgress' && <span className="tag tag-requested">In progress</span>}
      </div>
      {s.bookedClinicianName && (
        <div className="person">
          <span>
            <Avatar name={s.bookedClinicianName} />
            {s.bookedClinicianName}
          </span>
          {s.needsOrientation && <OrientationBadge />}
          {s.status === 'Completed' && s.bookingId && (
            <Button className="btn-sm" onClick={rate}>
              Rate
            </Button>
          )}
        </div>
      )}
      {action}
      {s.bookingId && s.status !== 'Cancelled' && <ThreadToggle bookingId={s.bookingId} />}
    </article>
  )
}

function closeMenu(e: MouseEvent<HTMLElement>) {
  e.currentTarget.closest('details')?.removeAttribute('open')
}

function matches(s: Shift, search: string): boolean {
  const q = search.trim().toLowerCase()
  if (!q) return true
  return [s.unitName, humanize(s.discipline), s.bookedClinicianName ?? ''].some((v) =>
    v.toLowerCase().includes(q),
  )
}
