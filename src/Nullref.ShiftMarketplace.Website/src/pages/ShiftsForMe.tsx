import { lazy, Suspense, useMemo, useState } from 'react'
import { Link } from 'react-router-dom'
import { EmptyState, ErrorState } from '../components/ui'
import { ShiftsForMeSkeleton } from '../components/Skeleton'
import { StatusBadge } from '../components/StatusBadge'
import { formatDay, formatMoney, formatTime, humanize, zoneAbbreviation } from '../lib/format'
import { MAX_PAGE_SIZE } from '../lib/api'
import { SwapOffers } from '../components/SwapBoard'
import { useMyClinician, useShiftsForMe } from '../lib/queries'
import { milesToMeters, shiftPins, type MapPin } from '../lib/mapPins'

const MapView = lazy(() => import('../components/MapView'))

type How = 'all' | 'InstantBook' | 'Request'
type View = 'list' | 'map'

/** The open shifts this clinician is eligible for: the same eligibility engine the claim runs, so nothing listed here is a shift they cannot take. */
export default function ShiftsForMe() {
  const shifts = useShiftsForMe({ pageSize: MAX_PAGE_SIZE })
  const [how, setHow] = useState<How>('all')
  const [favouritesOnly, setFavouritesOnly] = useState(false)
  const [view, setView] = useState<View>('list')
  const me = useMyClinician(view === 'map')
  const items = shifts.data?.items
  const mapPins = useMemo<MapPin[]>(() => {
    const pins = shiftPins(
      (items ?? [])
        .filter((s) =>
          how === 'all' ? true : (s.claimMode === 'InstantBook') === (how === 'InstantBook'),
        )
        .filter((s) => !favouritesOnly || s.isFavoriteFacility),
    )
    const c = me.data
    if (c?.homeLatitude != null && c.homeLongitude != null) {
      pins.push({
        id: 'home',
        lat: c.homeLatitude,
        lng: c.homeLongitude,
        tone: 'home',
        title: 'Your home',
        lines: [],
      })
    }
    return pins
  }, [items, how, favouritesOnly, me.data])
  const ring = useMemo(() => {
    const c = me.data
    return c?.homeLatitude != null && c.homeLongitude != null
      ? { lat: c.homeLatitude, lng: c.homeLongitude, meters: milesToMeters(c.travelRadiusMiles) }
      : undefined
  }, [me.data])
  if (shifts.isPending) return <ShiftsForMeSkeleton />
  if (shifts.isError) return <ErrorState error={shifts.error} retry={() => void shifts.refetch()} />

  const shown = shifts.data.items
    .filter((s) =>
      how === 'all'
        ? true
        : how === 'InstantBook'
          ? s.claimMode === 'InstantBook'
          : s.claimMode !== 'InstantBook',
    )
    .filter((s) => !favouritesOnly || s.isFavoriteFacility)
    .sort((a, b) => a.start.localeCompare(b.start))
  const days = [...new Set(shown.map((s) => s.start.slice(0, 10)))]

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Shifts for me</h1>
          <p>Shifts you are credentialed and available for</p>
        </div>
      </div>
      <SwapOffers />
      {shifts.data.items.length === 0 ? (
        <section className="panel">
          <EmptyState>
            Nothing is open for you right now. New shifts appear here when a facility posts one you
            are credentialed for.
          </EmptyState>
        </section>
      ) : (
        <>
          <div className="page-tools">
            <div className="chips" role="group" aria-label="How you book">
              {(
                [
                  ['all', 'All'],
                  ['InstantBook', 'Instant book'],
                  ['Request', 'Request'],
                ] as const
              ).map(([value, label]) => (
                <button
                  key={value}
                  type="button"
                  className="chip"
                  aria-pressed={how === value}
                  onClick={() => setHow(value)}
                >
                  {label}
                </button>
              ))}
            </div>
            <div className="chips" role="group" aria-label="View">
              {(['list', 'map'] as const).map((v) => (
                <button
                  key={v}
                  type="button"
                  className="chip"
                  aria-pressed={view === v}
                  onClick={() => setView(v)}
                >
                  {v === 'list' ? 'List' : 'Map'}
                </button>
              ))}
            </div>
            <div className="chips">
              <button
                type="button"
                className="chip"
                aria-pressed={favouritesOnly}
                onClick={() => setFavouritesOnly(!favouritesOnly)}
              >
                ★ My favourite facilities
              </button>
            </div>
          </div>
          {shown.length === 0 && (
            <section className="panel">
              <EmptyState>No shifts match these filters.</EmptyState>
            </section>
          )}
          {view === 'map' && shown.length > 0 && (
            <Suspense fallback={<div className="skeleton" style={{ height: 420 }} />}>
              <MapView label="Open shifts near you" pins={mapPins} ring={ring} />
            </Suspense>
          )}
          {view === 'list' &&
            days.map((day) => (
              <section key={day} className="day-group" aria-labelledby={`day-${day}`}>
                <h2 id={`day-${day}`} className="day-label">
                  {formatDay(day)}
                </h2>
                <div className="card-grid">
                  {shown
                    .filter((s) => s.start.startsWith(day))
                    .map((s) => (
                      <article key={s.shiftId} className="shift-card">
                        <div className="shift-card-head">
                          <Link to={`/shifts/${s.shiftId}`} className="shift-card-link">
                            <span className="shift-card-day">{formatDay(s.start)}</span>
                            <span className="shift-card-time">
                              {formatTime(s.start)} - {formatTime(s.end)}{' '}
                              {zoneAbbreviation(s.timeZoneId, s.start)}
                            </span>
                          </Link>
                          {s.myRequestStatus && <StatusBadge status={s.myRequestStatus} />}
                        </div>
                        <div>
                          <strong>{s.facilityName}</strong>
                          <div className="muted small">{s.unitName}</div>
                        </div>
                        <div className="tags">
                          {s.isFavoriteFacility && (
                            <span className="tag tag-warning">★ Your favourite</span>
                          )}
                          {s.isFavorite && <span className="tag tag-info">Asked for you</span>}
                          <span className="tag">{humanize(s.discipline)}</span>
                          <span className="tag">
                            {s.claimMode === 'InstantBook' ? 'Instant book' : 'Request'}
                          </span>
                          {s.incentiveAmount > 0 && (
                            <span className="tag tag-success">
                              +{formatMoney(s.incentiveAmount)} incentive
                            </span>
                          )}
                        </div>
                        <div className="row row-between">
                          <span className="shift-card-pay">{formatMoney(s.payRate)}/hr</span>
                          <span className="muted small">
                            {s.distanceMiles == null ? '-' : `${Math.round(s.distanceMiles)} mi`}
                          </span>
                        </div>
                      </article>
                    ))}
                </div>
              </section>
            ))}
        </>
      )}
    </>
  )
}
