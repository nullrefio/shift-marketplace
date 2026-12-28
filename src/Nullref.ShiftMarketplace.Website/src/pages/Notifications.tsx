import { useState } from 'react'
import { useAuth } from '../auth/auth'
import { Button, ConfirmDialog, ErrorState, PagedRows, Pager, Switch } from '../components/ui'
import { NotificationsSkeleton } from '../components/Skeleton'
import type { ColumnBone } from '../components/Skeleton'
import { StatusBadge } from '../components/StatusBadge'
import { channelLabel, formatLocal, humanize } from '../lib/format'
import {
  useNotificationSettings,
  useNotifications,
  useOutboxMessage,
  useUpdateNotificationSettings,
} from '../lib/queries'
import { Icon } from '../components/Icon'
import { ChannelBadge } from '../components/ChannelBadge'
import { MessageDialog } from '../components/MessageDialog'
import type { NotificationChannel, NotificationSettings, NotificationStatus } from '../lib/api'

const PAGE_SIZE = 15
const RESULTS: NotificationStatus[] = ['Queued', 'Sent', 'Delivered', 'Skipped', 'Failed']
const CHANNELS: NotificationChannel[] = ['Log', 'Email', 'Sms', 'Push', 'InApp']
const LOG_COLUMNS: ColumnBone[] = [
  { w: '70%' },
  { w: '60%' },
  { pill: true },
  { pill: true },
  { w: '80%' },
  { button: true },
]

type Channel = 'push' | 'email' | 'sms'

/** What was sent to whom and why (skips included), and the two kill switches, both off by default. */
export default function Notifications() {
  const { can } = useAuth()
  const [result, setResult] = useState<NotificationStatus | null>(null)
  const [channel, setChannel] = useState<NotificationChannel | null>(null)
  const [pageNumber, setPageNumber] = useState(1)
  const log = useNotifications({
    status: result ?? undefined,
    channel: channel ?? undefined,
    pageNumber,
    pageSize: PAGE_SIZE,
  })
  const delivered = useNotifications({ status: 'Delivered', pageSize: 1 })
  const skipped = useNotifications({ status: 'Skipped', pageSize: 1 })
  const failed = useNotifications({ status: 'Failed', pageSize: 1 })
  const settings = useNotificationSettings()
  const update = useUpdateNotificationSettings()
  const [turnOn, setTurnOn] = useState<Channel | null>(null)
  const [viewing, setViewing] = useState<string | null>(null)
  const message = useOutboxMessage(viewing)

  if (log.isPending || settings.isPending) return <NotificationsSkeleton />
  if (log.isError) return <ErrorState error={log.error} />
  if (settings.isError) return <ErrorState error={settings.error} />
  const s = settings.data
  const manage = can('NotificationSettingsManage')
  const count = (query: typeof delivered) => query.data?.totalItems ?? 0

  const toggle = (which: Channel, enabled: boolean) => {
    if (enabled) setTurnOn(which)
    else update.mutate(withSwitch(s, which, false))
  }

  const rows = log.data.items
  const filtered = result !== null || channel !== null

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Notifications</h1>
          <p>What was sent to whom and why, including what was skipped.</p>
        </div>
        <div className="page-tools">
          <Button className="btn-sm" onClick={() => void log.refetch()}>
            Refresh log
          </Button>
        </div>
      </div>

      <div className="kpis kpi-strip">
        <div className="kpi">
          <div className="kpi-label">Email</div>
          <div className="kpi-value">{s.emailEnabled ? 'On' : 'Off'}</div>
        </div>
        <div className="kpi">
          <div className="kpi-label">Text messages</div>
          <div className="kpi-value">{s.smsEnabled ? 'On' : 'Off'}</div>
        </div>
        <div className="kpi">
          <div className="kpi-label">Push</div>
          <div className="kpi-value">{s.pushEnabled ? 'On' : 'Off'}</div>
        </div>
        <div className="kpi">
          <div className="kpi-label">Offers per clinician per day</div>
          <div className="kpi-value">{s.maxOffersPerClinicianPerDay}</div>
        </div>
        <div className="kpi">
          <div className="kpi-label">Delivered</div>
          <div className="kpi-value">{count(delivered)}</div>
        </div>
        <div className="kpi">
          <div className="kpi-label">Skipped</div>
          <div className="kpi-value">{count(skipped)}</div>
        </div>
        <div className={count(failed) > 0 ? 'kpi kpi-alert' : 'kpi'}>
          <div className="kpi-label">Failed</div>
          <div className="kpi-value">{count(failed)}</div>
        </div>
      </div>

      <section className="panel" aria-labelledby="switches-title">
        <div className="panel-head">
          <div>
            <h2 id="switches-title">Kill switches</h2>
            <p>
              Nothing is sent on a channel while its switch is off. A change here lasts until the
              service restarts; deployments set <code>Notifications__EmailEnabled</code>,{' '}
              <code>Notifications__SmsEnabled</code> and <code>Notifications__PushEnabled</code>.
            </p>
          </div>
        </div>
        <div className="panel-body">
          {!manage && (
            <p className="muted">
              The switches are read-only: changing them needs the notification settings permission.
            </p>
          )}
          {update.error && <ErrorState error={update.error} />}
          <div className="stack">
            <Switch
              label="Email"
              checked={s.emailEnabled}
              disabled={!manage || update.isPending}
              onChange={(on) => toggle('email', on)}
            />
            <Switch
              label="Text messages"
              checked={s.smsEnabled}
              disabled={!manage || update.isPending}
              onChange={(on) => toggle('sms', on)}
            />
            <Switch
              label="Push notifications"
              checked={s.pushEnabled}
              disabled={!manage || update.isPending}
              onChange={(on) => toggle('push', on)}
            />
          </div>
        </div>
      </section>

      <section className="panel" aria-labelledby="log-title">
        <div className="panel-head">
          <div className="row">
            <h2 id="log-title">Notification log</h2>
            <span className="count">{log.data.totalItems}</span>
          </div>
          <div className="page-tools">
            <div className="chips" role="group" aria-label="Filter by result">
              <button
                type="button"
                className="chip"
                aria-pressed={result === null}
                onClick={() => {
                  setResult(null)
                  setPageNumber(1)
                }}
              >
                All results
              </button>
              {RESULTS.map((r) => (
                <button
                  key={r}
                  type="button"
                  className="chip"
                  aria-pressed={result === r}
                  onClick={() => {
                    setResult(r)
                    setPageNumber(1)
                  }}
                >
                  {humanize(r)}
                </button>
              ))}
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
                All channels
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
        </div>
        {rows.length === 0 ? (
          <div className="empty-inline">
            <Icon name="bell" size={24} />
            <div>
              <strong>{filtered ? 'No matches' : 'Nothing has been sent yet'}</strong>
              {filtered && <p>Try a different result or channel.</p>}
            </div>
          </div>
        ) : (
          <>
            <PagedRows
              loading={log.isPlaceholderData}
              cols={LOG_COLUMNS}
              label="Loading notifications"
            >
              <div className="table-wrap">
                <table className="data-table">
                  <thead>
                    <tr>
                      <th scope="col">When</th>
                      <th scope="col">What</th>
                      <th scope="col">Channel</th>
                      <th scope="col">Result</th>
                      <th scope="col">Why</th>
                      <th scope="col">
                        <span className="sr-only">Message</span>
                      </th>
                    </tr>
                  </thead>
                  <tbody>
                    {rows.map((n) => (
                      <tr key={n.notificationLogId}>
                        <td className="nowrap">{formatLocal(n.sentUtc)}</td>
                        <td>{humanize(n.kind)}</td>
                        <td>
                          <ChannelBadge channel={n.channel} />
                        </td>
                        <td>
                          <StatusBadge status={n.status} />
                        </td>
                        <td>{n.reason ?? '-'}</td>
                        <td>
                          {n.outboxMessageId && (
                            <Button
                              className="btn-sm"
                              onClick={() => setViewing(n.outboxMessageId ?? null)}
                            >
                              View message
                            </Button>
                          )}
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            </PagedRows>
            <Pager
              pageNumber={log.data.pageNumber}
              pageSize={log.data.pageSize}
              totalItems={log.data.totalItems}
              onPage={setPageNumber}
              busy={log.isPlaceholderData}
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

      <ConfirmDialog
        open={turnOn !== null}
        title={`Turn ${turnOn === 'sms' ? 'text messages' : (turnOn ?? 'email')} on?`}
        consequence={
          <p>
            Messages will go to clinicians by {turnOn === 'sms' ? 'text message' : turnOn} as soon
            as this is on.
          </p>
        }
        confirmLabel="Turn on"
        danger
        busy={update.isPending}
        onConfirm={() => {
          if (!turnOn) return
          update.mutate(withSwitch(s, turnOn, true), { onSettled: () => setTurnOn(null) })
        }}
        onCancel={() => setTurnOn(null)}
      />
    </>
  )
}

function withSwitch(s: NotificationSettings, which: Channel, on: boolean): NotificationSettings {
  if (which === 'push') return { ...s, pushEnabled: on }
  if (which === 'sms') return { ...s, smsEnabled: on }
  return { ...s, emailEnabled: on }
}
