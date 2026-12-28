import { useEffect, useRef, useState } from 'react'
import { Button, ConfirmDialog, ErrorState, Field } from '../components/ui'
import { ChannelBadge } from '../components/ChannelBadge'
import { NotificationsSkeleton } from '../components/Skeleton'
import { humanize } from '../lib/format'
import {
  useMessagePreview,
  useMessageTemplates,
  useResetMessageTemplate,
  useSaveMessageTemplate,
} from '../lib/queries'
import type { MessageTemplate, NotificationChannel, NotificationKind } from '../lib/api'

const CHANNELS: NotificationChannel[] = ['Sms', 'Email', 'Push']
type Slot = 'subject' | 'text' | 'html'

/** The wording of every notification by kind and channel, with the fields each can use and a preview of what goes out. */
export default function MessageTemplates() {
  const templates = useMessageTemplates()
  const [kind, setKind] = useState<NotificationKind>('ShiftOffered')
  const [channel, setChannel] = useState<NotificationChannel>('Sms')

  if (templates.isPending) return <NotificationsSkeleton />
  if (templates.isError)
    return <ErrorState error={templates.error} retry={() => void templates.refetch()} />

  const kinds = [...new Set(templates.data.map((t) => t.kind))]
  const current = templates.data.find((t) => t.kind === kind && t.channel === channel)
  const customChannels = (k: NotificationKind) =>
    templates.data.filter((t) => t.kind === k && t.isCustom).length

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Message templates</h1>
          <p>
            The wording of each message, by channel. Fields in double braces are filled in when the
            message goes out.
          </p>
        </div>
      </div>

      <div className="template-layout">
        <section className="panel" aria-labelledby="kinds-title">
          <div className="panel-head">
            <h2 id="kinds-title">Messages</h2>
          </div>
          <ul className="template-kinds">
            {kinds.map((k) => (
              <li key={k}>
                <button
                  type="button"
                  className="template-kind"
                  aria-current={k === kind ? 'true' : undefined}
                  onClick={() => setKind(k)}
                >
                  <span>{humanize(k)}</span>
                  {customChannels(k) > 0 && <span className="badge badge-info">Edited</span>}
                </button>
              </li>
            ))}
          </ul>
        </section>

        <section className="panel" aria-labelledby="editor-title">
          <div className="panel-head">
            <h2 id="editor-title">{humanize(kind)}</h2>
            <div className="chips" role="group" aria-label="Channel">
              {CHANNELS.map((c) => (
                <button
                  key={c}
                  type="button"
                  className="chip"
                  aria-pressed={channel === c}
                  onClick={() => setChannel(c)}
                >
                  <ChannelBadge channel={c} />
                </button>
              ))}
            </div>
          </div>
          {current && (
            <Editor
              key={`${current.kind}.${current.channel}.${current.isCustom}.${current.bodyText}.${current.subject ?? ''}`}
              template={current}
            />
          )}
        </section>
      </div>
    </>
  )
}

function Editor({ template }: { template: MessageTemplate }) {
  const sms = template.channel === 'Sms'
  const email = template.channel === 'Email'
  const [subject, setSubject] = useState(template.subject ?? '')
  const [text, setText] = useState(template.bodyText)
  const [html, setHtml] = useState(template.isCustom ? (template.bodyHtml ?? '') : '')
  const [confirmReset, setConfirmReset] = useState(false)
  const save = useSaveMessageTemplate()
  const reset = useResetMessageTemplate()
  const preview = useMessagePreview()
  const focused = useRef<Slot>('text')
  const fields = {
    subject: useRef<HTMLInputElement>(null),
    text: useRef<HTMLTextAreaElement>(null),
    html: useRef<HTMLTextAreaElement>(null),
  }

  const body = {
    subject: sms ? undefined : subject,
    bodyText: text,
    bodyHtml: email && html.trim() ? html : undefined,
  }
  const draft = JSON.stringify(body)
  const { mutate: render } = preview
  useEffect(() => {
    const timer = setTimeout(
      () => render({ kind: template.kind, channel: template.channel, body: JSON.parse(draft) }),
      350,
    )
    return () => clearTimeout(timer)
  }, [draft, render, template.kind, template.channel])

  const insert = (name: string) => {
    const slot = sms && focused.current === 'subject' ? 'text' : focused.current
    const token = `{{${name}}}`
    const el = fields[slot].current
    const [value, set] =
      slot === 'subject'
        ? [subject, setSubject]
        : slot === 'html'
          ? [html, setHtml]
          : [text, setText]
    const at = el?.selectionStart ?? value.length
    const end = el?.selectionEnd ?? at
    set(value.slice(0, at) + token + value.slice(end))
    requestAnimationFrame(() => {
      el?.focus()
      el?.setSelectionRange(at + token.length, at + token.length)
    })
  }

  const dirty =
    text !== template.bodyText ||
    subject !== (template.subject ?? '') ||
    (email && html !== (template.isCustom ? (template.bodyHtml ?? '') : ''))
  const error = save.error ?? reset.error
  const shown = preview.data

  return (
    <div className="panel-body stack">
      <div className="template-columns">
        <div className="stack">
          {!sms && (
            <Field label={email ? 'Subject' : 'Headline'}>
              {(id) => (
                <input
                  id={id}
                  ref={fields.subject}
                  value={subject}
                  maxLength={300}
                  onFocus={() => (focused.current = 'subject')}
                  onChange={(e) => setSubject(e.target.value)}
                />
              )}
            </Field>
          )}
          <Field
            label="Text"
            hint={sms ? 'One text message holds 160 characters, with the link in.' : undefined}
          >
            {(id) => (
              <textarea
                id={id}
                ref={fields.text}
                rows={sms ? 4 : 8}
                value={text}
                maxLength={2000}
                onFocus={() => (focused.current = 'text')}
                onChange={(e) => setText(e.target.value)}
              />
            )}
          </Field>
          {email && (
            <Field
              label="Email layout (optional)"
              hint="Leave empty to use the standard layout around the text."
            >
              {(id) => (
                <textarea
                  id={id}
                  ref={fields.html}
                  rows={6}
                  value={html}
                  maxLength={10000}
                  onFocus={() => (focused.current = 'html')}
                  onChange={(e) => setHtml(e.target.value)}
                />
              )}
            </Field>
          )}
          <div>
            <p className="muted">Fields you can use. Click one to add it where you are typing.</p>
            <div className="merge-fields">
              {template.mergeFields.map((f) => (
                <button
                  key={f.name}
                  type="button"
                  className="chip"
                  title={`${f.description}, for example: ${f.sample}`}
                  onClick={() => insert(f.name)}
                >
                  {`{{${f.name}}}`}
                </button>
              ))}
            </div>
          </div>
        </div>

        <div className="stack">
          <h3>Preview</h3>
          {preview.isError && <p className="field-error">{preview.error.message}</p>}
          {shown && (
            <>
              {shown.subject && (
                <p>
                  <strong>{shown.subject}</strong>
                </p>
              )}
              {email && shown.html ? (
                <iframe
                  className="message-frame"
                  title="Email preview"
                  sandbox=""
                  srcDoc={shown.html}
                />
              ) : sms ? (
                <div className="sms-thread">
                  <p className="sms-bubble sms-in">{shown.text}</p>
                </div>
              ) : (
                <div className="push-card">
                  <p>{shown.text}</p>
                </div>
              )}
              {sms && (
                <p className={shown.length > shown.limit ? 'field-error' : 'muted'}>
                  {shown.length} of {shown.limit} characters
                </p>
              )}
            </>
          )}
        </div>
      </div>

      {error && <ErrorState error={error} />}
      <div className="row">
        <Button
          variant="primary"
          busy={save.isPending}
          disabled={!dirty}
          onClick={() => save.mutate({ kind: template.kind, channel: template.channel, body })}
        >
          Save wording
        </Button>
        {template.isCustom && (
          <Button onClick={() => setConfirmReset(true)}>Go back to the standard wording</Button>
        )}
      </div>

      <ConfirmDialog
        open={confirmReset}
        title="Go back to the standard wording?"
        consequence={
          <p>
            Your wording for this message and channel is removed. New messages use the standard
            wording.
          </p>
        }
        confirmLabel="Use standard wording"
        busy={reset.isPending}
        onConfirm={() =>
          reset.mutate(
            { kind: template.kind, channel: template.channel },
            { onSettled: () => setConfirmReset(false) },
          )
        }
        onCancel={() => setConfirmReset(false)}
      />
    </div>
  )
}
