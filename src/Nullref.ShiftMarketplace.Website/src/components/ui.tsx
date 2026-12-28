import { useEffect, useId, useRef } from 'react'
import type { ButtonHTMLAttributes, ReactNode } from 'react'
import { ApiError } from '../lib/api'
import { PanelTableSkeleton } from './Skeleton'
import type { ColumnBone } from './Skeleton'

export function Spinner({ label = 'Loading' }: { label?: string }) {
  return (
    <div className="state" role="status" aria-live="polite">
      <span className="spinner" aria-hidden="true" /> {label}...
    </div>
  )
}

/** Shows the server's own message. Never substitutes made-up data (standards.md §26). */
export function ErrorState({ error, retry }: { error: unknown; retry?: () => void }) {
  const message =
    error instanceof ApiError
      ? error.message
      : 'Something went wrong. Check your connection and try again.'
  return (
    <div className="state state-error" role="alert">
      <p>{message}</p>
      {retry && (
        <button type="button" className="btn" onClick={retry}>
          Try again
        </button>
      )}
    </div>
  )
}

/**
 * Footer for a server-paged list: "Showing 26-50 of 650" with Previous and Next. `pageNumber` is 1-based, as the API's is.
 * Renders nothing for an empty list. `busy` (the next page is on its way) disables both buttons so a second click cannot skip a page.
 */
export function Pager({
  pageNumber,
  pageSize,
  totalItems,
  onPage,
  busy,
}: {
  pageNumber: number
  pageSize: number
  totalItems: number
  onPage: (pageNumber: number) => void
  busy?: boolean
}) {
  if (totalItems === 0) return null
  const pages = Math.max(1, Math.ceil(totalItems / pageSize))
  const first = (pageNumber - 1) * pageSize + 1
  const last = Math.min(totalItems, pageNumber * pageSize)
  return (
    <div className="panel-foot">
      <span>
        Showing {first}-{last} of {totalItems}
      </span>
      {pages > 1 && (
        <div className="row">
          <button
            type="button"
            className="btn btn-sm"
            disabled={busy || pageNumber <= 1}
            onClick={() => onPage(pageNumber - 1)}
          >
            Previous
          </button>
          <button
            type="button"
            className="btn btn-sm"
            disabled={busy || pageNumber >= pages}
            onClick={() => onPage(pageNumber + 1)}
          >
            Next
          </button>
        </div>
      )}
    </div>
  )
}

/**
 * The rows of a server-paged table. Paged queries keep the previous page on screen while the next one loads
 * (`keepPreviousData`), which looks like nothing is happening; pass `loading={query.isPlaceholderData}` and the rows are
 * replaced by skeleton rows of the same shape until the new page arrives. Every paged or filtered list uses this.
 */
export function PagedRows({
  loading,
  cols,
  rows = 6,
  label,
  children,
}: {
  loading: boolean
  cols: ColumnBone[]
  rows?: number
  label?: string
  children: ReactNode
}) {
  if (!loading) return <>{children}</>
  return (
    <div className="paged-loading">
      <PanelTableSkeleton cols={cols} rows={rows} label={label ?? 'Loading'} />
    </div>
  )
}

/** For a screen that groups or searches a whole window and cannot page: says so when the window holds more than it loaded. */
export function PartialListNote({ shown, total }: { shown: number; total: number }) {
  if (total <= shown) return null
  return (
    <p className="muted" role="note">
      Showing the newest {shown} of {total}. Narrow the dates or the facility to see the rest.
    </p>
  )
}

export function EmptyState({ children }: { children: ReactNode }) {
  return <div className="state state-empty">{children}</div>
}

interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: 'primary' | 'danger' | 'quiet'
  busy?: boolean
}

export function Button({ variant, busy, disabled, children, className, ...rest }: ButtonProps) {
  const classes = ['btn', variant ? `btn-${variant}` : '', className ?? '']
    .filter(Boolean)
    .join(' ')
  return (
    <button
      type="button"
      {...rest}
      className={classes}
      disabled={disabled || busy}
      aria-busy={busy || undefined}
    >
      {busy ? 'Working...' : children}
    </button>
  )
}

/** An on/off toggle (a slider), for a setting that takes effect at once. Announced as a switch, operated like a checkbox. */
export function Switch({
  label,
  checked,
  disabled,
  onChange,
}: {
  label: string
  checked: boolean
  disabled?: boolean
  onChange: (checked: boolean) => void
}) {
  return (
    <label className="switch">
      <input
        type="checkbox"
        role="switch"
        checked={checked}
        disabled={disabled}
        onChange={(e) => onChange(e.target.checked)}
      />
      <span className="switch-track" aria-hidden="true" />
      <span className="switch-label">{label}</span>
    </label>
  )
}

export function Field({
  label,
  hint,
  children,
}: {
  label: string
  hint?: string
  children: (id: string) => ReactNode
}) {
  const id = useId()
  return (
    <div className="field">
      <label htmlFor={id}>{label}</label>
      {children(id)}
      {hint && <small>{hint}</small>}
    </div>
  )
}

/**
 * A modal dialog on the native dialog element (focus is trapped, Escape closes it) for a task that needs its own space,
 * such as a short form. `onClose` runs on Escape; the caller closes it by setting `open` to false.
 */
export function Dialog({
  open,
  title,
  className,
  onClose,
  children,
}: {
  open: boolean
  title: string
  className?: string
  onClose: () => void
  children: ReactNode
}) {
  const ref = useRef<HTMLDialogElement>(null)
  const titleId = useId()
  useEffect(() => {
    const dialog = ref.current
    if (!dialog) return
    if (open && !dialog.open) {
      if (dialog.showModal) dialog.showModal()
      else dialog.setAttribute('open', '')
    }
    if (!open && dialog.open) {
      if (dialog.close) dialog.close()
      else dialog.removeAttribute('open')
    }
  }, [open])

  return (
    <dialog
      ref={ref}
      className={['dialog', className ?? ''].filter(Boolean).join(' ')}
      aria-labelledby={titleId}
      onCancel={(e) => {
        e.preventDefault()
        onClose()
      }}
    >
      <h2 id={titleId}>{title}</h2>
      {open && children}
    </dialog>
  )
}

/**
 * Irreversible actions go behind this, and the text says what will really happen (standards.md §26).
 * Built on the native dialog element so focus is trapped and Escape closes it.
 */
export function ConfirmDialog({
  open,
  title,
  consequence,
  confirmLabel,
  danger,
  busy,
  onConfirm,
  onCancel,
}: {
  open: boolean
  title: string
  consequence: ReactNode
  confirmLabel: string
  danger?: boolean
  busy?: boolean
  onConfirm: () => void
  onCancel: () => void
}) {
  const ref = useRef<HTMLDialogElement>(null)
  useEffect(() => {
    const dialog = ref.current
    if (!dialog) return
    if (open && !dialog.open) {
      if (dialog.showModal) dialog.showModal()
      else dialog.setAttribute('open', '')
    }
    if (!open && dialog.open) {
      if (dialog.close) dialog.close()
      else dialog.removeAttribute('open')
    }
  }, [open])

  return (
    <dialog ref={ref} className="dialog" aria-labelledby="dialog-title" onCancel={onCancel}>
      <h2 id="dialog-title">{title}</h2>
      <div className="stack">{consequence}</div>
      <div className="row row-end">
        <Button onClick={onCancel}>Cancel</Button>
        <Button variant={danger ? 'danger' : 'primary'} busy={busy} onClick={onConfirm}>
          {confirmLabel}
        </Button>
      </div>
    </dialog>
  )
}
