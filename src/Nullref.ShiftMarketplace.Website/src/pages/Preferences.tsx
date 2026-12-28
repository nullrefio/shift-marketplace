import { useState } from 'react'
import { useAuth } from '../auth/auth'
import { Avatar } from '../components/Avatar'
import { Icon } from '../components/Icon'
import { Button, ConfirmDialog, EmptyState, ErrorState } from '../components/ui'
import { PreferencesSkeleton } from '../components/Skeleton'
import { useBlocks, useFavorites, useRemoveBlock, useRemoveFavorite } from '../lib/queries'

interface Pending {
  kind: 'favourite' | 'block'
  clinicianId: string
  name: string
}

/** A facility's favourites (notified and ranked first) and its do-not-send list. Blocks are added by agency staff; the reason is theirs alone. */
export default function Preferences() {
  const { user } = useAuth()
  const facilityId = user?.facilityId ?? undefined
  const favorites = useFavorites(facilityId)
  const blocks = useBlocks(facilityId)
  const removeFavorite = useRemoveFavorite()
  const removeBlock = useRemoveBlock()
  const [pending, setPending] = useState<Pending | null>(null)

  if (!facilityId)
    return (
      <EmptyState>
        Favourites and blocks belong to a facility; sign in as a facility user.
      </EmptyState>
    )
  if (favorites.isPending || blocks.isPending) return <PreferencesSkeleton />
  if (favorites.isError) return <ErrorState error={favorites.error} />
  if (blocks.isError) return <ErrorState error={blocks.error} />

  const confirm = () => {
    if (!pending) return
    const done = { onSuccess: () => setPending(null) }
    const args = { facilityId, clinicianId: pending.clinicianId }
    if (pending.kind === 'favourite') removeFavorite.mutate(args, done)
    else removeBlock.mutate(args, done)
  }
  const busy = removeFavorite.isPending || removeBlock.isPending
  const error = removeFavorite.error ?? removeBlock.error

  return (
    <>
      <div className="page-head">
        <div>
          <h1>Favourites and blocks</h1>
          <p>
            Favourites are offered your shifts first. Blocked clinicians are never offered this
            facility&apos;s shifts.
          </p>
        </div>
      </div>
      {error && <ErrorState error={error} />}
      <div className="detail-grid">
        <section className="panel detail-aside" aria-labelledby="fav-title">
          <div className="panel-head">
            <div className="row">
              <h2 id="fav-title">Favourites</h2>
              <span className="count">{favorites.data.length}</span>
            </div>
          </div>
          {favorites.data.length === 0 ? (
            <div className="empty-inline">
              <Icon name="bell" size={24} />
              <div>
                <strong>No favourites yet</strong>
                <p>Add one from a shift&apos;s request list on the fill board.</p>
              </div>
            </div>
          ) : (
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th scope="col">Clinician</th>
                    <th scope="col">
                      <span className="sr-only">Actions</span>
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {favorites.data.map((f) => (
                    <tr key={f.clinicianId}>
                      <td>
                        <span className="person-cell">
                          <Avatar name={f.clinicianName} />
                          <span className="person-name">{f.clinicianName}</span>
                        </span>
                      </td>
                      <td className="num">
                        <Button
                          className="btn-sm"
                          onClick={() =>
                            setPending({
                              kind: 'favourite',
                              clinicianId: f.clinicianId,
                              name: f.clinicianName,
                            })
                          }
                        >
                          Remove
                        </Button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>

        <section className="panel detail-aside" aria-labelledby="block-title">
          <div className="panel-head">
            <div className="row">
              <h2 id="block-title">Do not send</h2>
              <span className="count">{blocks.data.length}</span>
            </div>
          </div>
          {blocks.data.length === 0 ? (
            <div className="empty-inline">
              <Icon name="bell" size={24} />
              <div>
                <strong>Nobody is blocked</strong>
                <p>Agency staff add blocks; they will appear here.</p>
              </div>
            </div>
          ) : (
            <div className="table-wrap">
              <table className="data-table">
                <thead>
                  <tr>
                    <th scope="col">Clinician</th>
                    <th scope="col">
                      <span className="sr-only">Actions</span>
                    </th>
                  </tr>
                </thead>
                <tbody>
                  {blocks.data.map((b) => (
                    <tr key={b.clinicianId}>
                      <td>
                        <span className="person-cell">
                          <Avatar name={b.clinicianName} />
                          <span className="person-name">{b.clinicianName}</span>
                        </span>
                      </td>
                      <td className="num">
                        <Button
                          className="btn-sm"
                          onClick={() =>
                            setPending({
                              kind: 'block',
                              clinicianId: b.clinicianId,
                              name: b.clinicianName,
                            })
                          }
                        >
                          Unblock
                        </Button>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </section>
      </div>

      <ConfirmDialog
        open={pending !== null}
        title={pending?.kind === 'block' ? 'Unblock this clinician?' : 'Remove this favourite?'}
        consequence={
          pending?.kind === 'block' ? (
            <p>{pending.name} will be offered your shifts again.</p>
          ) : (
            <p>
              {pending?.name} will no longer be offered your shifts first. They can still be offered
              them like any other clinician.
            </p>
          )
        }
        confirmLabel={pending?.kind === 'block' ? 'Unblock' : 'Remove'}
        danger={pending?.kind === 'favourite'}
        busy={busy}
        onConfirm={confirm}
        onCancel={() => setPending(null)}
      />
    </>
  )
}
