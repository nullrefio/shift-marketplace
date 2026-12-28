import { useState } from 'react'
import { useNavigate, useParams } from 'react-router-dom'
import { KpiSkeleton } from '../components/Skeleton'
import { Button, ConfirmDialog, EmptyState, ErrorState, Field, Spinner } from '../components/ui'
import * as api from '../lib/api'
import { formatDate, formatMoney, humanize, todayIso } from '../lib/format'
import { useBusinessReview, useEmailBusinessReview } from '../lib/queries'
import { isMonth, lastFullMonth, monthName, recentMonths } from '../lib/reviewMonth'
import { useFacilityChoice } from '../lib/useFacilityChoice'

const percent = (value: number | null | undefined) => (value == null ? '-' : `${value}%`)

/** One facility's month on one printable page: fills, hours, spend, savings, budget, who worked most, reliability and the gaps. */
export default function BusinessReview() {
  const params = useParams()
  const navigate = useNavigate()
  const { facilityId: own, facilities, chosen, own: isOwn } = useFacilityChoice()
  const today = todayIso()
  const month = isMonth(params.month) ? params.month : lastFullMonth(today)
  const facilityId = params.facilityId ?? own
  const review = useBusinessReview(facilityId, month)
  const email = useEmailBusinessReview()
  const [confirming, setConfirming] = useState(false)
  const [sent, setSent] = useState<string | null>(null)
  const [downloadError, setDownloadError] = useState<string | null>(null)
  const [downloading, setDownloading] = useState(false)

  const open = (nextFacility: string | undefined, nextMonth: string) => {
    if (nextFacility) void navigate(`/reports/business-review/${nextFacility}/${nextMonth}`)
  }

  const pdf = async () => {
    if (!facilityId) return
    setDownloading(true)
    setDownloadError(null)
    try {
      await api.downloadBusinessReviewPdf(facilityId, month)
    } catch (e) {
      setDownloadError(e instanceof Error ? e.message : 'The PDF could not be made.')
    } finally {
      setDownloading(false)
    }
  }

  const r = review.data
  // The latest months, with the month in the URL kept in the list even when it is older than that.
  const months = recentMonths(today).includes(month)
    ? recentMonths(today)
    : [...recentMonths(today), month]
  return (
    <>
      <div className="page-head page-head-thirds no-print">
        <div>
          <h1>Business review</h1>
          <p>
            {r
              ? `${r.facilityName}, ${r.monthLabel}`
              : 'A month of shifts, spend and savings on one page'}
          </p>
        </div>
        <div className="page-tools">
          {!isOwn && (
            <Field label="Facility">
              {(id) => (
                <select
                  id={id}
                  value={facilityId ?? chosen}
                  onChange={(e) => open(e.target.value, month)}
                >
                  {facilities.data?.map((f) => (
                    <option key={f.facilityId} value={f.facilityId}>
                      {f.name}
                    </option>
                  ))}
                </select>
              )}
            </Field>
          )}
          <Field label="Month">
            {(id) => (
              <select id={id} value={month} onChange={(e) => open(facilityId, e.target.value)}>
                {months.map((m) => (
                  <option key={m} value={m}>
                    {monthName(m)}
                  </option>
                ))}
              </select>
            )}
          </Field>
        </div>
        <div className="actions-row actions-inline">
          {r && (
            <>
              <Button className="btn-sm" onClick={() => window.print()}>
                Print
              </Button>
              <Button className="btn-sm" busy={downloading} onClick={() => void pdf()}>
                Download PDF
              </Button>
              <Button className="btn-sm" variant="primary" onClick={() => setConfirming(true)}>
                Email to facility
              </Button>
            </>
          )}
        </div>
      </div>

      {!facilityId || review.isPending ? (
        <>
          <KpiSkeleton count={4} />
          <Spinner label="Loading the review" />
        </>
      ) : review.isError ? (
        <ErrorState error={review.error} retry={() => void review.refetch()} />
      ) : (
        r && (
          <article className="review" aria-label={`Business review for ${r.monthLabel}`}>
            <header className="review-title print-only">
              <h1>{r.facilityName}: business review</h1>
              <p>{r.monthLabel}</p>
            </header>

            {downloadError && (
              <p className="field-error" role="alert">
                {downloadError}
              </p>
            )}
            {sent && (
              <p className="callout" role="status">
                {sent}
              </p>
            )}

            {r.isMonthInProgress && (
              <p className="callout" role="status">
                {r.monthLabel} is still running. These figures cover through{' '}
                {formatDate(r.coversThrough)}.
              </p>
            )}

            <section className="kpis" aria-label="The month in numbers">
              <div className="kpi">
                <div className="kpi-label">Fill rate</div>
                <div className="kpi-value">{percent(r.fill.fillRatePercent)}</div>
                <div className="kpi-note">
                  {r.fill.filled} filled of {r.fill.posted} posted
                </div>
              </div>
              <div className="kpi">
                <div className="kpi-label">Hours billed</div>
                <div className="kpi-value">{r.spend.billedHours}</div>
                <div className="kpi-note">{r.spend.shiftsWorked} shifts worked</div>
              </div>
              <div className="kpi">
                <div className="kpi-label">Spend</div>
                <div className="kpi-value">{formatMoney(r.spend.revenue)}</div>
                <div className="kpi-note">
                  {formatMoney(r.spend.incentiveSpend)} in incentives,{' '}
                  {formatMoney(r.spend.cancellationFeeRevenue)} in cancellation fees
                </div>
              </div>
              <div className="kpi">
                <div className="kpi-label">Saved against your baseline</div>
                <div className="kpi-value">
                  {r.savings.savings == null ? '-' : formatMoney(r.savings.savings)}
                </div>
                <div className="kpi-note">
                  {r.savings.savings == null
                    ? 'No baseline on file'
                    : `Same hours at baseline: ${formatMoney(r.savings.baselineCost)}`}
                </div>
              </div>
            </section>

            <section className="panel" aria-labelledby="rv-fill">
              <div className="panel-head">
                <h2 id="rv-fill">Filling shifts</h2>
              </div>
              <div className="panel-body">
                <p>
                  {r.fill.posted} shifts were posted: {r.fill.filled} filled, {r.fill.unfilled} went
                  unfilled and {r.fill.cancelled} were cancelled.{' '}
                  {r.medianHoursToFill == null
                    ? 'No shift was filled, so there is no time to fill yet.'
                    : `Half of the filled shifts were taken within ${r.medianHoursToFill} hours of posting.`}
                </p>
              </div>
            </section>

            <section className="panel" aria-labelledby="rv-budget">
              <div className="panel-head">
                <h2 id="rv-budget">Budget</h2>
              </div>
              {r.budget.every((b) => b.budget == null) ? (
                <EmptyState>No budget was set for {r.monthLabel}.</EmptyState>
              ) : (
                <div className="table-wrap">
                  <table className="data-table">
                    <thead>
                      <tr>
                        <th scope="col">Unit</th>
                        <th scope="col">Budget</th>
                        <th scope="col">Spent or booked</th>
                        <th scope="col">Of budget</th>
                      </tr>
                    </thead>
                    <tbody>
                      {r.budget
                        .filter((b) => b.budget != null)
                        .map((b) => (
                          <tr key={b.facilityUnitId ?? 'facility'}>
                            <td>{b.name}</td>
                            <td>{formatMoney(b.budget)}</td>
                            <td>{formatMoney(b.projected)}</td>
                            <td>
                              {percent(b.projectedPercentOfBudget)}
                              {b.overBudget && (
                                <span className="badge badge-danger"> Over budget</span>
                              )}
                            </td>
                          </tr>
                        ))}
                    </tbody>
                  </table>
                </div>
              )}
            </section>

            <section className="panel" aria-labelledby="rv-clinicians">
              <div className="panel-head">
                <h2 id="rv-clinicians">Clinicians who worked most</h2>
              </div>
              {r.topClinicians.length === 0 ? (
                <EmptyState>No shifts were worked in {r.monthLabel}.</EmptyState>
              ) : (
                <div className="table-wrap">
                  <table className="data-table">
                    <thead>
                      <tr>
                        <th scope="col">Clinician</th>
                        <th scope="col">Discipline</th>
                        <th scope="col">Shifts</th>
                        <th scope="col">Hours</th>
                      </tr>
                    </thead>
                    <tbody>
                      {r.topClinicians.map((c) => (
                        <tr key={c.clinicianId}>
                          <td>
                            {c.name}
                            {c.isFavorite && <span className="badge badge-info"> Favourite</span>}
                          </td>
                          <td>{humanize(c.discipline)}</td>
                          <td>{c.shifts}</td>
                          <td>{c.hours}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </section>

            <section className="panel" aria-labelledby="rv-reliability">
              <div className="panel-head">
                <h2 id="rv-reliability">Reliability</h2>
              </div>
              <div className="panel-body">
                <p>
                  {r.reliability.bookings} bookings: {r.reliability.noShows} no-shows,{' '}
                  {r.reliability.lateCancels} late{' '}
                  {r.reliability.lateCancels === 1 ? 'cancellation' : 'cancellations'} by clinicians
                  and {r.reliability.lateCheckIns} late arrivals.
                </p>
              </div>
            </section>

            <section className="panel" aria-labelledby="rv-unmet">
              <div className="panel-head">
                <h2 id="rv-unmet">Where shifts went unfilled</h2>
              </div>
              <div className="panel-body">
                {r.unmetHighlights.length === 0 ? (
                  <p>Every shift posted for {r.monthLabel} was filled.</p>
                ) : (
                  <ul className="plain-list">
                    {r.unmetHighlights.map((line) => (
                      <li key={line}>{line}</li>
                    ))}
                  </ul>
                )}
              </div>
            </section>

            <ConfirmDialog
              open={confirming}
              title="Email this review?"
              consequence={
                <p>
                  The {r.monthLabel} summary goes to the managers of {r.facilityName} by email. They
                  can open the full review from Shift Marketplace.
                </p>
              }
              confirmLabel="Send email"
              busy={email.isPending}
              onCancel={() => setConfirming(false)}
              onConfirm={() =>
                email.mutate(
                  { facilityId: r.facilityId, month },
                  {
                    onSuccess: (result) => {
                      setConfirming(false)
                      setSent(
                        result.recipients === 0
                          ? `No manager is set up at ${r.facilityName}, so nothing was sent.`
                          : `Sent to ${result.recipients} ${result.recipients === 1 ? 'manager' : 'managers'}.`,
                      )
                    },
                  },
                )
              }
            />
            {email.isError && <ErrorState error={email.error} />}
          </article>
        )
      )}
    </>
  )
}
