import { useState } from 'react'
import { Button, EmptyState, ErrorState, PagedRows, Pager } from '../components/ui'
import { ChannelBadge } from '../components/ChannelBadge'
import { MessageDialog } from '../components/MessageDialog'
import { NotificationsSkeleton } from '../components/Skeleton'
import type { ColumnBone } from '../components/Skeleton'
import { StatusBadge } from '../components/StatusBadge'
import { channelLabel, formatLocal, humanize } from '../lib/format'
import { useClinicianMessage, useClinicianMessages, useMyClinician } from '../lib/queries'
import type { NotificationChannel } from '../lib/api'

const PAGE_SIZE = 15
const MESSAGE_COLUMNS: ColumnBone[] = [
  { w: '70%' },
  { pill: true },
  { w: '90%' },
  { pill: true },
  { button: true },
]
const CHANNELS: NotificationChannel[] = ['Sms', 'Email', 'Push', 'InApp']

/** What the clinician was sent, newest first, as they received it. */
export default function Messages() {
  const me = useMyClinician()
  const clinicianId = me.data?.clinicianId
  const [channel, setChannel] = useState<NotificationChannel | null>(null)
  const [pageNumber, setPageNumber] = useState(1)
  const [viewing, setViewing] = useState<string | null>(null)
  const list = useClinicianMessages(clinicianId, {
    channel: channel ?? undefined,
    pageNumber,
    pageSize: PAGE_SIZE,
  })
  const message = useClinicianMessage(clinicianId, viewing)

  if (me.isPending || list.isPending) return <NotificationsSkeleton />
  if (me.isError) return <ErrorState error={me.error} />
  if (list.isError) return <ErrorState error={list.error} />
  const rows = list.data.items

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Messages</h1>
          <p>What we sent you about shifts, bookings and changes.</p>
        </div>
      </div>

      <section className="panel" aria-labelledby="messages-title">
        <div className="panel-head">
          <div className="row">
            <h2 id="messages-title">Your messages</h2>
            <span className="count">{list.data.totalItems}</span>
          </div>
          <div className="chips" role="group" aria-label="Filter by channel">
            <button
              type="button"
              className="chip"
              aria-pressed={channel === null}
              onClick={() => {
                setChannel(null)
                setPageNumber(1)
              }}
            >
              All
            </button>
            {CHANNELS.map((c) => (
              <button
                key={c}
                type="button"
                className="chip"
                aria-pressed={channel === c}
                onClick={() => {
                  setChannel(c)
                  setPageNumber(1)
                }}
              >
                {channelLabel(c)}
              </button>
            ))}
          </div>
        </div>
        {rows.length === 0 ? (
          <EmptyState>
            <strong>No messages yet</strong>
            <p>When a shift is offered or your booking changes, it shows up here.</p>
          </EmptyState>
        ) : (
          <>
            <PagedRows
              loading={list.isPlaceholderData}
              cols={MESSAGE_COLUMNS}
              label="Loading messages"
            >
              <div className="table-wrap">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th scope="col">When</th>
                      <th scope="col">Channel</th>
                      <th scope="col">Message</th>
                      <th scope="col">Status</th>
                      <th scope="col">
                        <span className="sr-only">Open</span>
                      </th>
                    </tr>
                  </thead>
                  <tbody>
                    {rows.map((m) => (
                      <tr key={m.outboxMessageId}>
                        <td className="nowrap">{formatLocal(m.queuedUtc)}</td>
                        <td>
                          <ChannelBadge channel={m.channel} />
                        </td>
                        <td>
                          <strong>{m.subject ?? humanize(m.kind)}</strong>
                          <div className="muted clamp">{m.preview}</div>
                        </td>
                        <td>
                          <StatusBadge status={m.status} />
                        </td>
                        <td>
                          <Button className="btn-sm" onClick={() => setViewing(m.outboxMessageId)}>
                            View message
                          </Button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </PagedRows>
            <Pager
              pageNumber={list.data.pageNumber}
              pageSize={list.data.pageSize}
              totalItems={list.data.totalItems}
              onPage={setPageNumber}
              busy={list.isPlaceholderData}
            />
          </>
        )}
      </section>

      <MessageDialog
        open={viewing !== null}
        message={message.data}
        loading={message.isPending && viewing !== null}
        error={message.error}
        onClose={() => setViewing(null)}
      />
    </>
  )
}
