import { useState } from 'react'
import { Button, ErrorState } from './ui'
import { groupByDay, senderLabel } from '../lib/shiftDay'
import { formatLocalTime } from '../lib/format'
import { useSendShiftMessage, useShiftMessages } from '../lib/queries'

/** The conversation about one booking between the clinician, the facility and the agency. */
export function ShiftThread({ bookingId }: { bookingId: string }) {
  const messages = useShiftMessages(bookingId)
  const send = useSendShiftMessage()
  const [text, setText] = useState('')

  const submit = () => {
    const body = text.trim()
    if (body) send.mutate({ bookingId, body }, { onSuccess: () => setText('') })
  }

  return (
    <div className="thread">
      {messages.isError ? (
        <ErrorState error={messages.error} retry={() => void messages.refetch()} />
      ) : messages.isPending ? (
        <p className="muted small">Loading messages...</p>
      ) : messages.data.length === 0 ? (
        <p className="muted small">No messages yet. Ask about arrival, parking or who to find.</p>
      ) : (
        <div className="thread-list" role="log" aria-label="Messages">
          {groupByDay(messages.data).map((g) => (
            <div key={g.day}>
              <div className="thread-day">{g.day}</div>
              {g.items.map((m) => (
                <div key={m.messageId} className={`thread-message${m.isMine ? ' is-mine' : ''}`}>
                  <div className="thread-meta">
                    <strong>{m.isMine ? 'You' : m.senderName}</strong>
                    <span className="muted"> · {senderLabel(m.senderRole)} · </span>
                    <span className="muted">{formatLocalTime(m.sentUtc)}</span>
                  </div>
                  <p>{m.body}</p>
                </div>
              ))}
            </div>
          ))}
        </div>
      )}
      <form
        className="thread-form"
        onSubmit={(e) => {
          e.preventDefault()
          submit()
        }}
      >
        <label className="sr-only" htmlFor={`thread-${bookingId}`}>
          Message
        </label>
        <textarea
          id={`thread-${bookingId}`}
          value={text}
          maxLength={1000}
          rows={2}
          placeholder="Write a message"
          onChange={(e) => setText(e.target.value)}
        />
        <Button type="submit" variant="primary" busy={send.isPending} disabled={text.trim() === ''}>
          Send
        </Button>
      </form>
      {send.isError && <ErrorState error={send.error} />}
    </div>
  )
}

/** A "Messages" disclosure that loads the thread only when it is opened. */
export function ThreadToggle({ bookingId }: { bookingId: string }) {
  const [open, setOpen] = useState(false)
  return (
    <div className="thread-toggle">
      <button
        type="button"
        className="btn btn-sm"
        aria-expanded={open}
        onClick={() => setOpen((v) => !v)}
      >
        {open ? 'Hide messages' : 'Messages'}
      </button>
      {open && <ShiftThread bookingId={bookingId} />}
    </div>
  )
}
