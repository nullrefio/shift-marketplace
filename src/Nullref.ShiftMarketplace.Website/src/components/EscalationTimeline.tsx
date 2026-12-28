import { ErrorState } from './ui'
import { Bone, Loading } from './Skeleton'
import { formatLocal } from '../lib/format'
import { useShiftEscalation } from '../lib/queries'
import type { EscalationTimelineItem } from '../lib/api'

/** Where a shift is on its facility's escalation plan: posted, each step that ran or is planned, and when it was filled. */
export function EscalationTimeline({ shiftId }: { shiftId: string }) {
  const timeline = useShiftEscalation(shiftId)
  if (timeline.isPending)
    return (
      <Loading label="Loading the timeline">
        <section className="panel">
          <div className="panel-body">
            <Bone w="60%" h={14} />
            <Bone w="40%" h={14} />
          </div>
        </section>
      </Loading>
    )
  if (timeline.isError) return <ErrorState error={timeline.error} />
  if (!timeline.data.isEnabled && timeline.data.items.length <= 1) return null
  return <EscalationSteps items={timeline.data.items} />
}

export function EscalationSteps({ items }: { items: EscalationTimelineItem[] }) {
  return (
    <section className="panel" aria-labelledby="escalation-title">
      <div className="panel-head">
        <h2 id="escalation-title">How it was offered</h2>
      </div>
      <ol className="timeline" data-demo="escalation-timeline">
        {items.map((item, i) => (
          <li
            key={`${item.kind}-${item.action ?? ''}-${i}`}
            className={item.done ? 'done' : 'planned'}
          >
            <span className="timeline-dot" aria-hidden="true" />
            <div>
              <strong>{item.label}</strong>
              {item.audienceCount != null && item.done && item.kind === 'step' && (
                <span className="muted"> · {item.audienceCount} reached</span>
              )}
              {item.detail && <div className="muted small">{item.detail}</div>}
              {item.at && (
                <div className="muted small">
                  {item.done ? '' : 'Planned for '}
                  {formatLocal(item.at)}
                </div>
              )}
            </div>
          </li>
        ))}
      </ol>
    </section>
  )
}
