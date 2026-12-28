import { useEffect, useId, useRef, useState } from 'react'
import { NavLink, useLocation } from 'react-router-dom'
import { isActive, matchesExactly, type NavLinkItem } from '../lib/navGroups'

/** One header menu: a button that opens a short list of links. It closes on navigating, on Escape and on a click elsewhere. */
export function NavMenu({
  label,
  links,
  visible,
}: {
  label: string
  links: NavLinkItem[]
  visible: NavLinkItem[]
}) {
  const [open, setOpen] = useState(false)
  const { pathname } = useLocation()
  const root = useRef<HTMLDivElement>(null)
  const panel = useId()

  useEffect(() => setOpen(false), [pathname])
  useEffect(() => {
    if (!open) return
    const close = (e: MouseEvent) => {
      if (!root.current?.contains(e.target as Node)) setOpen(false)
    }
    const escape = (e: KeyboardEvent) => {
      if (e.key === 'Escape') setOpen(false)
    }
    document.addEventListener('mousedown', close)
    document.addEventListener('keydown', escape)
    return () => {
      document.removeEventListener('mousedown', close)
      document.removeEventListener('keydown', escape)
    }
  }, [open])

  const active = links.some((l) => isActive(l, pathname, visible))
  return (
    <div className="nav-menu" ref={root}>
      <button
        type="button"
        className="nav-menu-btn"
        aria-expanded={open}
        aria-controls={panel}
        data-active={active || undefined}
        onClick={() => setOpen(!open)}
      >
        {label}
        <span aria-hidden="true" className="nav-caret">
          ▾
        </span>
      </button>
      {open && (
        <ul id={panel} className="nav-panel">
          {links.map((l) => (
            <li key={l.to}>
              <NavLink to={l.to} end={matchesExactly(l, visible)}>
                {l.label}
              </NavLink>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
