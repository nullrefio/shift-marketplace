import { Button } from './ui'
import { formatMoney } from '../lib/format'
import type { IncentiveRecommendation } from '../lib/api'

/** What has filled similar shifts, with the shifts it is based on. One click applies it; the base rate is never touched. */
export function RecommendationNote({
  recommendation: r,
  current,
  firstOfMany,
  onApply,
}: {
  recommendation: IncentiveRecommendation
  current: number
  firstOfMany: boolean
  onApply: (amount: number) => void
}) {
  const label = r.basis === 'RateCard' ? 'Rate card' : 'Recommended'
  return (
    <div className="recommendation" role="status" aria-label="Recommended incentive">
      <div>
        <strong>
          {label}: {r.incentiveAmount > 0 ? formatMoney(r.incentiveAmount) : 'no incentive'}
        </strong>
        <p className="muted small">
          {r.summary}
          {firstOfMany && ' Worked out for the first shift in the week.'}
        </p>
      </div>
      {r.incentiveAmount > 0 && r.incentiveAmount !== current && (
        <Button className="btn-sm" onClick={() => onApply(r.incentiveAmount)}>
          Apply recommendation
        </Button>
      )}
    </div>
  )
}
