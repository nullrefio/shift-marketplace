import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Icon } from './Icon'
import { formatLocal, formatLocalTime, formatPhone } from '../lib/format'
import type { Phone } from '../lib/api'

export type PhoneTab = 'texts' | 'email' | 'push'

const TABS: { id: PhoneTab; label: string }[] = [
  { id: 'texts', label: 'Messages' },
  { id: 'email', label: 'Mail' },
  { id: 'push', label: 'Notifications' },
]

/**
 * A clinician's phone: the text thread with a composer, the email inbox and the notifications, from what was really sent them.
 * Nothing here is simulated on screen; it shows the outbox and posts the typed text as the clinician's own.
 */
export function PhoneFrame({
  phone,
  onSend,
  sending,
  initialTab = 'texts',
}: {
  phone: Phone
  onSend: (body: string) => void
  sending?: boolean
  initialTab?: PhoneTab
}) {
  const [tab, setTab] = useState<PhoneTab>(initialTab)
  const [draft, setDraft] = useState('')
  const [openEmail, setOpenEmail] = useState<string | null>(null)
  const end = useRef<HTMLDivElement>(null)
  const last = phone.texts.at(-1)?.id

  useEffect(() => {
    if (tab === 'texts') end.current?.scrollIntoView?.({ block: 'end' })
  }, [last, tab])

  const submit = (e: FormEvent) => {
    e.preventDefault()
    const body = draft.trim()
    if (!body) return
    onSend(body)
    setDraft('')
  }
  const email = phone.emails.find((x) => x.id === openEmail)

  return (
    <div className="phone" role="group" aria-label={`${phone.name}'s phone`}>
      <div className="phone-bar">
        <strong>{phone.name}</strong>
        <span>{phone.number ? formatPhone(phone.number) : 'No number'}</span>
      </div>

      <div className="phone-screen">
        {tab === 'texts' && (
          <div className="phone-thread" aria-live="polite">
            {phone.texts.length === 0 && <p className="phone-empty">No messages yet.</p>}
            {phone.texts.map((t) => (
              <p
                key={t.id}
                className={t.fromClinician ? 'sms-bubble sms-out' : 'sms-bubble sms-in'}
              >
                {t.body}
                <time dateTime={t.timestamp} title={formatLocal(t.timestamp)}>
                  {formatLocalTime(t.timestamp)}
                </time>
              </p>
            ))}
            <div ref={end} />
          </div>
        )}

        {tab === 'email' && !email && (
          <ul className="phone-list">
            {phone.emails.length === 0 && <li className="phone-empty">Inbox is empty.</li>}
            {phone.emails.map((m) => (
              <li key={m.id}>
                <button type="button" onClick={() => setOpenEmail(m.id)}>
                  <strong>{m.subject}</strong>
                  <span>{m.bodyText.replace(/\s+/g, ' ').slice(0, 90)}</span>
                  <time dateTime={m.timestamp}>{formatLocal(m.timestamp)}</time>
                </button>
              </li>
            ))}
          </ul>
        )}
        {tab === 'email' && email && (
          <div className="phone-mail">
            <button type="button" className="btn btn-sm" onClick={() => setOpenEmail(null)}>
              Back to inbox
            </button>
            <strong>{email.subject}</strong>
            {email.bodyHtml ? (
              <iframe
                className="message-frame"
                title="Email as received"
                sandbox=""
                srcDoc={email.bodyHtml}
              />
            ) : (
              <p>{email.bodyText}</p>
            )}
          </div>
        )}

        {tab === 'push' && (
          <ul className="phone-list">
            {phone.pushes.length === 0 && <li className="phone-empty">No notifications.</li>}
            {phone.pushes.map((p) => (
              <li key={p.id} className="push-card">
                <strong>{p.title}</strong>
                <p>{p.body}</p>
                <time dateTime={p.timestamp}>{formatLocal(p.timestamp)}</time>
              </li>
            ))}
          </ul>
        )}
      </div>

      {tab === 'texts' && (
        <form className="phone-compose" data-demo="phone-composer" onSubmit={submit}>
          <label className="sr-only" htmlFor="phone-draft">
            Text message
          </label>
          <input
            id="phone-draft"
            value={draft}
            onChange={(e) => setDraft(e.target.value)}
            placeholder="Text message"
            autoComplete="off"
            maxLength={1600}
          />
          <button
            type="submit"
            className="btn btn-primary btn-sm"
            disabled={sending || !draft.trim()}
          >
            Send
          </button>
        </form>
      )}

      <div className="phone-tabs" role="tablist" aria-label="Phone apps">
        {TABS.map((t) => (
          <button
            key={t.id}
            type="button"
            role="tab"
            aria-selected={tab === t.id}
            onClick={() => setTab(t.id)}
          >
            <Icon
              name={t.id === 'texts' ? 'message' : t.id === 'email' ? 'mail' : 'bell'}
              size={18}
            />
            <span>{t.label}</span>
          </button>
        ))}
      </div>
    </div>
  )
}
