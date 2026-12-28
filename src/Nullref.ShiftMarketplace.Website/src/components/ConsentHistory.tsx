import { formatLocal, formatPhone } from '../lib/format'
import type { ConsentEvent } from '../lib/api'

const HOW: Record<string, string> = { App: 'In the app', Keyword: 'By replying to a text' }

/** Every time texts were turned on or off, newest first: what was decided, how, for which number, and the wording version agreed to. */
export function ConsentHistory({ events }: { events: ConsentEvent[] }) {
  if (events.length === 0)
    return <p className="muted consent-empty">Nothing yet. Texts have never been turned on.</p>
  return (
    <div className="table-wrap">
      <table className="data-table">
        <thead>
          <tr>
            <th scope="col">When</th>
            <th scope="col">What</th>
            <th scope="col">How</th>
            <th scope="col">Number</th>
          </tr>
        </thead>
        <tbody>
          {events.map((e) => (
            <tr key={e.id}>
              <td>{formatLocal(e.recordedTimestamp)}</td>
              <td>
                <span className={e.granted ? 'badge badge-success' : 'badge badge-neutral'}>
                  {e.granted ? 'Turned on' : 'Turned off'}
                </span>
              </td>
              <td>{HOW[e.source] ?? e.source}</td>
              <td>{formatPhone(e.phone)}</td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
