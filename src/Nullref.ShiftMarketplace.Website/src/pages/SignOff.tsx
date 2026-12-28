import { useState } from 'react'
import { Button, Dialog, EmptyState, ErrorState, Field } from '../components/ui'
import { PageHeadBones } from '../components/Skeleton'
import { describeDistance } from '../lib/geo'
import {
  formatDateTime,
  formatDay,
  formatTime,
  humanize,
  toApiLocal,
  toInputLocal,
} from '../lib/format'
import { useApproveSignOff, useSignOffs } from '../lib/queries'
import type { SignOffItem } from '../lib/api'
import { useAuth } from '../auth/auth'

/** Worked shifts whose hours the facility is asked to confirm: approve as scheduled, or change the start and end and say why. */
export default function SignOff() {
  const { can } = useAuth()
  const [signed, setSigned] = useState(false)
  const list = useSignOffs(signed)

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Sign off hours</h1>
          <p>
            Confirm the hours worked. Pay and billing wait for this; after 48 hours without an
            answer the scheduled hours are confirmed for you.
          </p>
        </div>
        <div className="segmented" role="group" aria-label="Show">
          <button type="button" aria-pressed={!signed} onClick={() => setSigned(false)}>
            Waiting
          </button>
          <button type="button" aria-pressed={signed} onClick={() => setSigned(true)}>
            Signed off
          </button>
        </div>
      </div>
      {list.isPending ? (
        <PageHeadBones />
      ) : list.isError ? (
        <ErrorState error={list.error} retry={() => void list.refetch()} />
      ) : list.data.length === 0 ? (
        <EmptyState>
          {signed
            ? 'Nothing was signed off in the last 30 days.'
            : 'Every worked shift is signed off.'}
        </EmptyState>
      ) : (
        <div className="stack">
          {list.data.map((item) => (
            <SignOffRow key={item.bookingId} item={item} canApprove={can('ShiftPost')} />
          ))}
        </div>
      )}
    </>
  )
}

function SignOffRow({ item, canApprove }: { item: SignOffItem; canApprove: boolean }) {
  const approve = useApproveSignOff()
  const [adjusting, setAdjusting] = useState(false)
  const [start, setStart] = useState(toInputLocal(item.checkIn ?? item.start))
  const [end, setEnd] = useState(toInputLocal(item.checkOut ?? item.end))
  const [note, setNote] = useState('')

  const sign = (adjust: boolean) =>
    approve.mutate(
      {
        bookingId: item.bookingId,
        body: adjust
          ? { start: toApiLocal(start), end: toApiLocal(end), note }
          : { start: null, end: null, note: null },
      },
      { onSuccess: () => setAdjusting(false) },
    )

  return (
    <section className="panel" aria-label={`${item.clinicianName}, ${formatDay(item.start)}`}>
      <div className="panel-head">
        <div>
          <h2>
            {item.clinicianName} <span className="muted">· {humanize(item.discipline)}</span>
          </h2>
          <p>
            {item.facilityName}, {item.unitName} · {formatDay(item.start)}
          </p>
        </div>
        {item.outsideGeofence && (
          <span className="badge badge-warning" title="Checked in or out away from the facility">
            Away from the facility
          </span>
        )}
      </div>
      <div className="panel-body stack">
        <dl className="hours">
          <dt>Scheduled</dt>
          <dd>
            {formatTime(item.start)} to {formatTime(item.end)} · {item.scheduledHours} h
          </dd>
          <dt>Clocked</dt>
          <dd>
            {item.checkIn && item.checkOut
              ? `${formatTime(item.checkIn)} to ${formatTime(item.checkOut)} · ${item.clockedHours} h`
              : 'No check-in or check-out'}
          </dd>
          {(item.checkInDistanceMeters != null || item.checkOutDistanceMeters != null) && (
            <>
              <dt>Distance</dt>
              <dd>
                {item.checkInDistanceMeters != null &&
                  `${describeDistance(item.checkInDistanceMeters)} at check-in`}
                {item.checkInDistanceMeters != null && item.checkOutDistanceMeters != null && ', '}
                {item.checkOutDistanceMeters != null &&
                  `${describeDistance(item.checkOutDistanceMeters)} at check-out`}
              </dd>
            </>
          )}
          {item.isSignedOff ? (
            <>
              <dt>Signed off</dt>
              <dd>
                {item.adjustedStart && item.adjustedEnd
                  ? `${formatTime(item.adjustedStart)} to ${formatTime(item.adjustedEnd)} · ${item.billedHours} h${item.signOffNote ? `, ${item.signOffNote}` : ''}`
                  : `As scheduled · ${item.billedHours} h`}
                {item.signedOffAutomatically && ' (confirmed automatically)'}
              </dd>
            </>
          ) : (
            item.autoSignOn && (
              <>
                <dt>Confirmed for you</dt>
                <dd>{formatDateTime(item.autoSignOn)} if nobody answers</dd>
              </>
            )
          )}
        </dl>
        {!item.isSignedOff && canApprove && (
          <div className="actions-row actions-inline">
            <Button
              className="btn-sm"
              variant="primary"
              busy={approve.isPending && !adjusting}
              data-demo="approve-hours"
              onClick={() => sign(false)}
            >
              Approve hours
            </Button>
            <Button className="btn-sm" onClick={() => setAdjusting(true)}>
              Change the hours
            </Button>
          </div>
        )}
        {approve.isError && !adjusting && <ErrorState error={approve.error} />}
      </div>
      <Dialog
        open={adjusting}
        title="Change the hours"
        className="dialog-form"
        onClose={() => setAdjusting(false)}
      >
        <form
          className="stack"
          aria-label="Change the hours"
          onSubmit={(e) => {
            e.preventDefault()
            sign(true)
          }}
        >
          <p className="muted">
            {item.clinicianName}, {formatDay(item.start)}. Scheduled {formatTime(item.start)} to{' '}
            {formatTime(item.end)}.
          </p>
          <div className="form-grid">
            <Field label="Start">
              {(id) => (
                <input
                  id={id}
                  type="datetime-local"
                  value={start}
                  onChange={(e) => setStart(e.target.value)}
                />
              )}
            </Field>
            <Field label="End">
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
          <Field label="Why the hours changed" hint="The clinician sees this">
            {(id) => (
              <input
                id={id}
                maxLength={500}
                value={note}
                onChange={(e) => setNote(e.target.value)}
              />
            )}
          </Field>
          {approve.isError && <ErrorState error={approve.error} />}
          <div className="actions-row actions-inline">
            <Button type="button" className="btn-sm" onClick={() => setAdjusting(false)}>
              Cancel
            </Button>
            <Button
              type="submit"
              className="btn-sm"
              variant="primary"
              busy={approve.isPending}
              disabled={note.trim() === ''}
            >
              Approve changed hours
            </Button>
          </div>
        </form>
      </Dialog>
    </section>
  )
}
