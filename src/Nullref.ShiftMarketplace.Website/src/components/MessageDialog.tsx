import { useEffect, useRef } from 'react'
import { Button, ErrorState, Spinner } from './ui'
import { ChannelBadge } from './ChannelBadge'
import { StatusBadge } from './StatusBadge'
import { formatLocal, humanize } from '../lib/format'
import type { OutboxMessage } from '../lib/api'

/**
 * One message exactly as the recipient got it: an email in a sandboxed frame (no scripts, no outside access), a text as a
 * bubble, a push as a notification card. The wording is whatever the outbox holds, so this is what the recipient saw.
 */
export function MessageDialog({
  open,
  message,
  loading,
  error,
  onClose,
}: {
  open: boolean
  message?: OutboxMessage
  loading?: boolean
  error?: unknown
  onClose: () => void
}) {
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const dialog = ref.current
    if (!dialog) return
    if (open && !dialog.open) {
      if (dialog.showModal) dialog.showModal()
      else dialog.setAttribute('open', '')
    }
    if (!open && dialog.open) {
      if (dialog.close) dialog.close()
      else dialog.removeAttribute('open')
    }
  }, [open])

  return (
    <dialog
      ref={ref}
      className="dialog dialog-wide"
      aria-labelledby="message-title"
      onCancel={onClose}
    >
      <h2 id="message-title">Message</h2>
      {loading && <Spinner label="Loading message" />}
      {!!error && <ErrorState error={error} />}
      {message && <MessageBody message={message} />}
      <div className="row row-end">
        <Button onClick={onClose}>Close</Button>
      </div>
    </dialog>
  )
}

function stamp(value?: string | null) {
  return value ? formatLocal(value) : null
}

function MessageBody({ message }: { message: OutboxMessage }) {
  const times = [
    ['Queued', stamp(message.queuedUtc)],
    ['Sent', stamp(message.sentUtc)],
    ['Delivered', stamp(message.deliveredUtc)],
  ].filter(([, v]) => v)

  return (
    <div className="stack">
      <dl className="message-meta">
        <div>
          <dt>Channel</dt>
          <dd>
            <ChannelBadge channel={message.channel} />
          </dd>
        </div>
        <div>
          <dt>Status</dt>
          <dd>
            <StatusBadge status={message.status} />
          </dd>
        </div>
        <div>
          <dt>To</dt>
          <dd>{message.toAddress}</dd>
        </div>
        <div>
          <dt>About</dt>
          <dd>{humanize(message.kind)}</dd>
        </div>
        {times.map(([label, value]) => (
          <div key={label}>
            <dt>{label}</dt>
            <dd>{value}</dd>
          </div>
        ))}
        {message.notBeforeUtc && message.status === 'Queued' && (
          <div>
            <dt>Held until</dt>
            <dd>{stamp(message.notBeforeUtc)}</dd>
          </div>
        )}
      </dl>

      {message.channel === 'Email' && message.bodyHtml ? (
        <>
          <p>
            <strong>{message.subject}</strong>
          </p>
          <iframe
            className="message-frame"
            title="Email as received"
            sandbox=""
            srcDoc={message.bodyHtml}
          />
        </>
      ) : message.channel === 'Sms' ? (
        <div className="sms-thread">
          <p className="sms-bubble sms-in">{message.bodyText}</p>
        </div>
      ) : (
        <div className="push-card">
          {message.subject && <strong>{message.subject}</strong>}
          <p>{message.bodyText}</p>
        </div>
      )}
    </div>
  )
}
