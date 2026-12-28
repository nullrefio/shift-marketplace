/**
 * A value on a 0-100 scale as a short bar with the number beside it. Below `low` the bar is amber, from `high` it is
 * green, between them it is the primary colour. The number is always shown, so colour is never the only signal.
 */
export function Meter({
  value,
  low,
  high,
  suffix = '',
}: {
  value: number
  low: number
  high: number
  suffix?: string
}) {
  const band = value < low ? 'meter-low' : value >= high ? 'meter-high' : ''
  return (
    <div className={`meter ${band}`}>
      <div className="meter-track" aria-hidden="true">
        <div className="meter-fill" style={{ width: `${Math.max(0, Math.min(value, 100))}%` }} />
      </div>
      <span className="meter-value">
        {value}
        {suffix}
      </span>
    </div>
  )
}
