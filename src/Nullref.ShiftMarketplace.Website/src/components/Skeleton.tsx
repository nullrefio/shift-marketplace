import type { CSSProperties, ReactNode } from 'react'

/**
 * Loading skeletons. Every bone is built from the real layout classes (`panel`, `kpi`, `shift-card`, `data-table`...),
 * so the page keeps its shape while data loads and nothing jumps when it arrives.
 *
 * - `Bone` is the one primitive: a shimmering block, hidden from assistive tech.
 * - `Loading` wraps a whole skeleton in a polite status region ("Loading...") and holds it back ~120ms so a fast
 *   response never flashes one. Use one `Loading` per skeleton, at its root.
 * - The `*Bones` pieces are building blocks; the `*Skeleton` exports are ready to drop in where a page used `Spinner`.
 */

type Size = string | number

export function Bone({
  w,
  h,
  className,
  round,
  pill,
}: {
  w?: Size
  h?: Size
  className?: string
  round?: boolean
  pill?: boolean
}) {
  const style: CSSProperties = { width: w, height: h }
  const classes = ['sk', round ? 'sk-round' : '', pill ? 'sk-pill' : '', className ?? '']
    .filter(Boolean)
    .join(' ')
  return <span className={classes} style={style} aria-hidden="true" />
}

export function Loading({ label = 'Loading', children }: { label?: string; children: ReactNode }) {
  return (
    <div className="sk-region" role="status" aria-live="polite" aria-busy="true">
      <span className="sr-only">{label}...</span>
      <div aria-hidden="true">{children}</div>
    </div>
  )
}

/** Widths cycle so rows of bones look like real, uneven text. */
const VARY = [100, 78, 90, 64, 84, 72]
const vary = (i: number) => `${VARY[i % VARY.length]}%`

/* ---------- Building blocks ---------- */

export function PageHeadBones({ eyebrow, action }: { eyebrow?: boolean; action?: boolean }) {
  return (
    <div className="page-head">
      <div>
        {eyebrow && <Bone className="sk-eyebrow" />}
        <Bone className="sk-title" />
        <Bone className="sk-sub" />
      </div>
      {action && <Bone className="sk-btn" />}
    </div>
  )
}

export function KpiBones({ count = 4, strip }: { count?: number; strip?: boolean }) {
  return (
    <div className={strip ? 'kpis kpi-strip sk-kpi-strip' : 'kpis'}>
      {Array.from({ length: count }, (_, i) => (
        <div key={i} className="kpi">
          <Bone h="0.85rem" w="55%" />
          <Bone className="sk-kpi-value" />
          <Bone className="sk-kpi-note" />
        </div>
      ))}
    </div>
  )
}

export function StripBones({ items = 3 }: { items?: number }) {
  return (
    <div className="strip">
      {Array.from({ length: items }, (_, i) => (
        <Bone key={i} h="1.1rem" w={`${9 + (i % 3) * 2}rem`} />
      ))}
    </div>
  )
}

export function ChipBones({ widths = [3, 6, 5] }: { widths?: number[] }) {
  return (
    <div className="chips">
      {widths.map((w, i) => (
        <Bone key={i} className="sk-chip" w={`${w}rem`} />
      ))}
    </div>
  )
}

export function PanelHeadBones({ count, action }: { count?: boolean; action?: boolean }) {
  return (
    <div className="panel-head">
      <div className="sk-row">
        <Bone h="1.1rem" w="10rem" />
        {count && <Bone h="1.25rem" w="1.75rem" pill />}
      </div>
      {action && <Bone className="sk-btn-sm" w="6rem" />}
    </div>
  )
}

export interface ColumnBone {
  /** Bone width inside the cell, e.g. `70%` or `5rem`. */
  w?: string
  /** Right-align, like `.num` columns. */
  num?: boolean
  /** A rounded badge instead of a line of text. */
  pill?: boolean
  /** An avatar circle followed by a name. */
  person?: boolean
  /** A meter bar. */
  bar?: boolean
  /** A small button. */
  button?: boolean
}

/** A `data-table` of bones: one header row and `rows` body rows. Goes inside a `panel`. */
export function TableBones({ cols, rows = 5 }: { cols: ColumnBone[]; rows?: number }) {
  return (
    <div className="table-wrap">
      <table className="data-table sk-table">
        <thead>
          <tr>
            {cols.map((c, i) => (
              <th key={i} className={c.num ? 'num' : undefined}>
                <Bone h="0.7rem" w={c.num ? '2.5rem' : '4.5rem'} />
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {Array.from({ length: rows }, (_, r) => (
            <tr key={r}>
              {cols.map((c, i) => (
                <td key={i} className={c.num ? 'num' : undefined}>
                  <CellBone col={c} row={r} />
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}

function CellBone({ col, row }: { col: ColumnBone; row: number }) {
  if (col.person)
    return (
      <span className="person-cell">
        <Bone round w="2rem" h="2rem" />
        <Bone h="0.95rem" w={vary(row + 2)} />
      </span>
    )
  if (col.pill) return <Bone h="1.4rem" w="5rem" pill />
  if (col.bar)
    return (
      <span className="meter">
        <Bone h="0.4rem" className="sk-pill" w="70%" />
        <Bone h="0.9rem" w="2.25rem" />
      </span>
    )
  if (col.button) return <Bone className="sk-btn-sm" w="6rem" />
  return <Bone h="0.95rem" w={col.num ? '2rem' : vary(row + (col.w ? col.w.length : 0))} />
}

/** One shift card. `board` has the person row and full-width button of the fill board; the default is the clinician's list card. */
export function ShiftCardBones({ board }: { board?: boolean }) {
  return (
    <article className="shift-card" aria-hidden="true">
      <div className="shift-card-head">
        <div className="sk-stack">
          <Bone h="0.95rem" w="6rem" />
          <Bone h="0.8rem" w="8rem" />
        </div>
        {!board && <Bone h="1.4rem" w="4.5rem" pill />}
      </div>
      {!board && (
        <div className="sk-stack">
          <Bone h="1rem" w="70%" />
          <Bone h="0.8rem" w="40%" />
        </div>
      )}
      <div className="tags">
        <Bone h="1.4rem" w="4.5rem" pill />
        <Bone h="1.4rem" w="5.5rem" pill />
      </div>
      {board ? (
        <>
          <div className="sk-row">
            <Bone round w="1.5rem" h="1.5rem" />
            <Bone h="0.85rem" w="7rem" />
          </div>
          <Bone className="sk-btn-sm" w="100%" />
        </>
      ) : (
        <div className="sk-row sk-row-between">
          <Bone className="sk-pay" />
          <Bone h="0.8rem" w="2.5rem" />
        </div>
      )}
    </article>
  )
}

export function CardGridBones({ count = 6, board }: { count?: number; board?: boolean }) {
  return (
    <div className="card-grid">
      {Array.from({ length: count }, (_, i) => (
        <ShiftCardBones key={i} board={board} />
      ))}
    </div>
  )
}

/** A day heading followed by a grid of cards, as on the clinician's pages. */
export function DayGroupBones({ cards = 3 }: { cards?: number }) {
  return (
    <div className="day-group">
      <Bone h="0.85rem" w="9rem" className="day-label" />
      <CardGridBones count={cards} />
    </div>
  )
}

export function ChecksBones({ rows = 5 }: { rows?: number }) {
  return (
    <ul className="checks">
      {Array.from({ length: rows }, (_, i) => (
        <li key={i}>
          <Bone round w="1.1rem" h="1.1rem" />
          <Bone h="0.95rem" w={vary(i + 1)} />
        </li>
      ))}
    </ul>
  )
}

export function FactsBones({ rows = 5 }: { rows?: number }) {
  return (
    <dl className="facts sk-facts-list">
      {Array.from({ length: rows }, (_, i) => (
        <div key={i}>
          <Bone h="0.75rem" w="4.5rem" />
          <Bone h="1rem" w={vary(i + 2)} />
          <Bone h="0.8rem" w="55%" />
        </div>
      ))}
    </dl>
  )
}

export function FieldBones({ count = 2 }: { count?: number }) {
  return (
    <div className="form-grid">
      {Array.from({ length: count }, (_, i) => (
        <div key={i} className="field">
          <Bone className="sk-label" />
          <Bone className="sk-input" />
        </div>
      ))}
    </div>
  )
}

/** A panel with a titled head and whatever bones go inside. */
export function PanelBones({
  count,
  action,
  children,
}: {
  count?: boolean
  action?: boolean
  children: ReactNode
}) {
  return (
    <section className="panel">
      <PanelHeadBones count={count} action={action} />
      {children}
    </section>
  )
}

/** The heading panel of a shift page (status badge, title, when and where). */
export function ShiftHeadingBones() {
  return (
    <section className="panel detail-head">
      <div className="stack">
        <Bone h="1.4rem" w="5rem" pill />
        <Bone h="2rem" w="18rem" />
        <Bone h="1rem" w="22rem" />
      </div>
    </section>
  )
}

function RatesBones() {
  return (
    <PanelBones>
      <div className="panel-body sk-stack">
        <Bone h="1rem" w="90%" />
        <Bone h="1rem" w="80%" />
        <Bone h="1rem" w="85%" />
      </div>
    </PanelBones>
  )
}

/* ---------- Ready-made skeletons, one per place a page used to show a Spinner ---------- */

/** Any route that has not chosen its own yet (lazy page chunks, the access check, the account lookup). */
export function RouteSkeleton({ label = 'Loading' }: { label?: string }) {
  return (
    <Loading label={label}>
      <PageHeadBones action />
      <PanelBones count>
        <TableBones
          cols={[{ w: '60%' }, { w: '40%' }, { num: true }, { pill: true }, { button: true }]}
        />
      </PanelBones>
    </Loading>
  )
}

/** Data tables loading inside a panel that already has its own heading. */
export function PanelTableSkeleton({
  cols,
  rows = 5,
  label,
}: {
  cols: ColumnBone[]
  rows?: number
  label?: string
}) {
  return (
    <Loading label={label}>
      <TableBones cols={cols} rows={rows} />
    </Loading>
  )
}

export function KpiSkeleton({ count = 4 }: { count?: number }) {
  return (
    <Loading label="Loading totals">
      <KpiBones count={count} />
    </Loading>
  )
}

/** A select (or other single field) in a page's tool row. */
export function FieldSkeleton({ label }: { label?: string }) {
  return (
    <Loading label={label}>
      <div className="field sk-field">
        <Bone className="sk-label" />
        <Bone className="sk-input" />
      </div>
    </Loading>
  )
}

/** The fill board: summary strip and five columns of cards. */
export function BoardSkeleton() {
  const cards = [2, 3, 2, 3, 2]
  return (
    <Loading label="Loading the fill board">
      <StripBones items={4} />
      <div className="board-wrap">
        <div className="board">
          {cards.map((n, col) => (
            <section key={col} className="board-col">
              <header className="board-col-head">
                <Bone round w="0.6rem" h="0.6rem" />
                <Bone h="1rem" w="5rem" />
                <Bone h="1.2rem" w="1.6rem" pill />
              </header>
              {Array.from({ length: n }, (_, i) => (
                <ShiftCardBones key={i} board />
              ))}
            </section>
          ))}
        </div>
      </div>
    </Loading>
  )
}

export function ShiftsForMeSkeleton() {
  return (
    <Loading label="Loading shifts">
      <PageHeadBones />
      <div className="page-tools">
        <ChipBones widths={[3.5, 6.5, 5.5]} />
        <ChipBones widths={[10]} />
      </div>
      <DayGroupBones cards={3} />
      <DayGroupBones cards={3} />
    </Loading>
  )
}

export function ShiftDetailSkeleton() {
  return (
    <Loading label="Loading the shift">
      <ShiftHeadingBones />
      <div className="detail-grid">
        <div className="detail-aside">
          <PanelBones>
            <FactsBones rows={5} />
          </PanelBones>
          <RatesBones />
        </div>
        <div className="detail-main">
          <PanelBones>
            <div className="panel-body sk-stack">
              <Bone className="sk-btn" w="10rem" />
            </div>
          </PanelBones>
          <PanelBones>
            <ChecksBones rows={6} />
          </PanelBones>
        </div>
      </div>
    </Loading>
  )
}

export function ShiftRequestsSkeleton() {
  return (
    <Loading label="Loading the shift and its requests">
      <nav className="breadcrumb">
        <Bone h="0.9rem" w="5rem" />
        <Bone h="0.9rem" w="8rem" />
        <Bone h="0.9rem" w="9rem" />
      </nav>
      <ShiftHeadingBones />
      <div className="detail-grid">
        <div className="detail-aside">
          <PanelBones>
            <FactsBones rows={5} />
          </PanelBones>
          <RatesBones />
        </div>
        <div className="detail-main">
          <PanelBones count>
            <TableBones cols={CLINICIAN_COLUMNS_WITH_STATUS} rows={3} />
          </PanelBones>
          <PanelBones>
            <TableBones cols={CLINICIAN_COLUMNS} rows={5} />
          </PanelBones>
        </div>
      </div>
    </Loading>
  )
}

/** The columns of the "who could work this shift" table, also used for it while it loads on its own. */
const CLINICIAN_COLUMNS: ColumnBone[] = [
  { person: true },
  { bar: true },
  { num: true },
  { num: true },
  { button: true },
]
const CLINICIAN_COLUMNS_WITH_STATUS: ColumnBone[] = [
  { num: true },
  { person: true },
  { bar: true },
  { num: true },
  { num: true },
  { pill: true },
  { button: true },
]

/** The "who could work this shift" table while it loads on its own, inside a panel that already has its heading. */
export function CandidatesSkeleton() {
  return <PanelTableSkeleton label="Loading candidates" cols={CLINICIAN_COLUMNS} />
}

export function MyScheduleSkeleton() {
  return (
    <Loading label="Loading your schedule">
      <PageHeadBones />
      <StripBones items={3} />
      <PanelBones count>
        <div className="panel-body">
          <DayGroupBones cards={2} />
          <DayGroupBones cards={2} />
        </div>
      </PanelBones>
      <PanelBones count>
        <div className="panel-body">
          <DayGroupBones cards={3} />
        </div>
      </PanelBones>
    </Loading>
  )
}

export function AvailabilitySkeleton() {
  return (
    <Loading label="Loading your availability">
      <PageHeadBones />
      <section className="panel">
        <PanelHeadBones />
        <ul className="week-grid sk-week">
          {Array.from({ length: 7 }, (_, i) => (
            <li key={i}>
              <Bone h="1rem" w="5rem" />
              <div className="tags">
                {i % 3 !== 2 && <Bone h="1.6rem" w="7rem" pill />}
                {i % 2 === 0 && <Bone h="1.6rem" w="7rem" pill />}
              </div>
            </li>
          ))}
        </ul>
      </section>
      <PanelBones count>
        <TableBones cols={[{ w: '60%' }, { w: '60%' }, { button: true, num: true }]} rows={2} />
      </PanelBones>
      <PanelBones>
        <div className="panel-body">
          <FieldBones count={3} />
        </div>
      </PanelBones>
    </Loading>
  )
}

export function PostShiftsSkeleton() {
  return (
    <Loading label="Loading the posting form">
      <PageHeadBones />
      <div className="detail-grid">
        <div className="detail-main">
          <PanelBones>
            <div className="panel-body">
              <FieldBones count={2} />
              <FieldBones count={2} />
            </div>
          </PanelBones>
          <PanelBones>
            <div className="panel-body sk-gap">
              <ChipBones widths={[6, 6]} />
              <FieldBones count={3} />
            </div>
          </PanelBones>
        </div>
        <div className="detail-aside">
          <PanelBones>
            <div className="panel-body sk-stack">
              <Bone h="1rem" w="85%" />
              <Bone h="1rem" w="65%" />
              <Bone h="1rem" w="75%" />
            </div>
          </PanelBones>
        </div>
      </div>
    </Loading>
  )
}

export function PreferencesSkeleton() {
  const cols: ColumnBone[] = [{ person: true }, { button: true, num: true }]
  return (
    <Loading label="Loading favourites and blocks">
      <PageHeadBones />
      <div className="detail-grid">
        <section className="panel detail-aside">
          <PanelHeadBones count />
          <TableBones cols={cols} rows={4} />
        </section>
        <section className="panel detail-aside">
          <PanelHeadBones count />
          <TableBones cols={cols} rows={3} />
        </section>
      </div>
    </Loading>
  )
}

export function NotificationsSkeleton() {
  return (
    <Loading label="Loading notifications">
      <PageHeadBones action />
      <KpiBones count={7} strip />
      <PanelBones>
        <div className="panel-body sk-stack">
          <Bone h="1rem" w="90%" />
          <Bone h="1.25rem" w="12rem" />
          <Bone h="1.25rem" w="6rem" />
        </div>
      </PanelBones>
      <PanelBones count action>
        <TableBones
          cols={[{ w: '70%' }, { w: '60%' }, { pill: true }, { w: '50%' }, { w: '80%' }]}
          rows={6}
        />
      </PanelBones>
    </Loading>
  )
}

export function EligibilitySkeleton() {
  return (
    <Loading label="Loading shifts and clinicians">
      <PageHeadBones />
      <div className="page-tools">
        <div className="field sk-field">
          <Bone className="sk-label" />
          <Bone className="sk-input" />
        </div>
        <div className="field sk-field">
          <Bone className="sk-label" />
          <Bone className="sk-input" />
        </div>
      </div>
      <PanelBones>
        <div className="panel-body sk-stack">
          <Bone h="1rem" w="30%" />
        </div>
      </PanelBones>
    </Loading>
  )
}

/** The verdict tile and requirement list while the explanation is computed. */
export function VerdictSkeleton() {
  return (
    <Loading label="Checking eligibility">
      <div className="kpis">
        <div className="kpi">
          <Bone h="0.85rem" w="30%" />
          <Bone className="sk-kpi-value" w="9rem" />
          <Bone className="sk-kpi-note" w="90%" />
        </div>
      </div>
      <PanelBones>
        <ChecksBones rows={5} />
      </PanelBones>
    </Loading>
  )
}

/** The header while the account loads: nav links and the user chip. */
export function HeaderNavBones() {
  return (
    <>
      {[0, 1, 2].map((i) => (
        <Bone key={i} className="sk-nav-link" w={`${5 + i}rem`} />
      ))}
    </>
  )
}

export function UserChipBones() {
  return (
    <span className="user-chip" aria-hidden="true">
      <Bone round w="2rem" h="2rem" />
      <span className="sk-stack">
        <Bone h="0.85rem" w="6rem" />
        <Bone h="0.7rem" w="4rem" />
      </span>
    </span>
  )
}
