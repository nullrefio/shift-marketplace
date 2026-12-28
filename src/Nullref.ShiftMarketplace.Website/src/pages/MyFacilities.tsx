import { Button, EmptyState, ErrorState } from '../components/ui'
import { MyScheduleSkeleton } from '../components/Skeleton'
import { useFavoriteFacilities, useMyClinician, useSetFavoriteFacility } from '../lib/queries'

/** Every facility the clinician can work at. Starred ones rank first in "Shifts for me" and offer their shifts to the clinician sooner. */
export default function MyFacilities() {
  const me = useMyClinician()
  const clinicianId = me.data?.clinicianId
  const list = useFavoriteFacilities(clinicianId)
  const set = useSetFavoriteFacility()

  if (me.isError) return <ErrorState error={me.error} retry={() => void me.refetch()} />
  if (list.isError) return <ErrorState error={list.error} retry={() => void list.refetch()} />
  if (me.isPending || list.isPending) return <MyScheduleSkeleton />

  return (
    <>
      <div className="page-head">
        <div>
          <h1>My facilities</h1>
          <p>
            Star the places you like working. Their shifts come first in Shifts for me, and you hear
            about them sooner.
          </p>
        </div>
      </div>
      {set.isError && <ErrorState error={set.error} />}
      <section className="panel" aria-labelledby="facilities-title">
        <div className="panel-head">
          <h2 id="facilities-title">Facilities</h2>
          <span className="muted">{list.data.filter((f) => f.isFavorite).length} starred</span>
        </div>
        {list.data.length === 0 ? (
          <div className="panel-body">
            <EmptyState>No facilities are open for you yet.</EmptyState>
          </div>
        ) : (
          <div className="table-wrap">
            <table className="data-table">
              <thead>
                <tr>
                  <th scope="col">Facility</th>
                  <th scope="col">Where</th>
                  <th scope="col">Open shifts</th>
                  <th scope="col">Shifts you worked</th>
                  <th scope="col">
                    <span className="sr-only">Star</span>
                  </th>
                </tr>
              </thead>
              <tbody>
                {list.data.map((f) => (
                  <tr key={f.facilityId}>
                    <th scope="row">
                      {f.isFavorite && <span aria-hidden="true">★ </span>}
                      {f.name}
                    </th>
                    <td>{[f.city, f.state].filter(Boolean).join(', ') || '-'}</td>
                    <td>{f.openShifts}</td>
                    <td>{f.shiftsWorked}</td>
                    <td className="row row-end">
                      <Button
                        disabled={set.isPending}
                        aria-pressed={f.isFavorite}
                        aria-label={`${f.isFavorite ? 'Unstar' : 'Star'} ${f.name}`}
                        onClick={() =>
                          clinicianId &&
                          set.mutate({
                            clinicianId,
                            facilityId: f.facilityId,
                            favorite: !f.isFavorite,
                          })
                        }
                      >
                        {f.isFavorite ? '★ Starred' : '☆ Star'}
                      </Button>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </>
  )
}
