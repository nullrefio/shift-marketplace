import { humanize } from '../lib/format'

export type Tone = 'neutral' | 'info' | 'success' | 'warning' | 'danger'

/**
 * The one place a status gets its words and colour (standards.md §26). Statuses are compared as the enum names the API
 * sends. Meaning is never colour alone: the text is always there, and a symbol precedes it.
 */
const TONES: Record<string, Tone> = {
  // shift
  Draft: 'neutral',
  Open: 'info',
  Filled: 'success',
  InProgress: 'info',
  Completed: 'success',
  Cancelled: 'danger',
  Unfilled: 'warning',
  // booking
  Confirmed: 'success',
  CheckedIn: 'info',
  CancelledByClinician: 'danger',
  CancelledByFacility: 'danger',
  NoShow: 'danger',
  // earnings and instant pay
  Booked: 'neutral',
  Worked: 'info',
  SignedOff: 'success',
  Advanced: 'info',
  Paid: 'success',
  Requested: 'warning',
  // swaps
  SwappedOut: 'neutral',
  PendingApproval: 'warning',
  // request
  Pending: 'warning',
  Accepted: 'success',
  Declined: 'danger',
  Withdrawn: 'neutral',
  // notification
  Sent: 'success',
  Skipped: 'neutral',
  Failed: 'danger',
  Queued: 'info',
  Delivered: 'success',
}

const SYMBOLS: Record<Tone, string> = {
  neutral: '○',
  info: '◔',
  success: '✓',
  warning: '!',
  danger: '✕',
}

function toneFor(status: string): Tone {
  return TONES[status] ?? 'neutral'
}

export function StatusBadge({ status }: { status: string }) {
  const tone = toneFor(status)
  return (
    <span className={`badge badge-${tone}`} data-status={status}>
      <span aria-hidden="true">{SYMBOLS[tone]}</span> {humanize(status)}
    </span>
  )
}
