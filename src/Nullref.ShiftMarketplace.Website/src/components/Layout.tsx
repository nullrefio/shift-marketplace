import { Suspense } from 'react'
import { NavLink, Outlet, Link, useLocation } from 'react-router-dom'
import { useAuth } from '../auth/auth'
import { useTheme } from '../lib/theme'
import { Button } from './ui'
import { Avatar } from './Avatar'
import { Footer } from './Footer'
import { Icon } from './Icon'
import { HeaderNavBones, RouteSkeleton, UserChipBones } from './Skeleton'
import { humanize } from '../lib/format'
import { demoLoginEnabled } from '../lib/demoAccounts'
import { matchesExactly, navEntries } from '../lib/navGroups'
import { NavMenu } from './NavMenu'
import type { Permission } from '../lib/api'

/** `demo` links also show in a demo build (VITE_DEMO_LOGIN), for every persona; the API decides what each may open. */
const LINKS: { to: string; label: string; group: string; any: Permission[]; demo?: boolean }[] = [
  { to: '/shifts', label: 'Shifts for me', group: 'Work', any: ['ShiftClaim'] },
  { to: '/schedule', label: 'My schedule', group: 'Work', any: ['ShiftClaim'] },
  { to: '/my-facilities', label: 'My facilities', group: 'Work', any: ['ShiftClaim'] },
  { to: '/earnings', label: 'Earnings', group: 'Money', any: ['ShiftClaim'] },
  { to: '/availability', label: 'Availability', group: 'Work', any: ['ShiftClaim'] },
  { to: '/credentials', label: 'My credentials', group: 'Compliance', any: ['ShiftClaim'] },
  { to: '/post', label: 'Post shifts', group: 'Work', any: ['ShiftPost'] },
  { to: '/board', label: 'Fill board', group: 'Work', any: ['ShiftPost'] },
  { to: '/sign-off', label: 'Sign off hours', group: 'Work', any: ['ShiftPost'] },
  { to: '/preferences', label: 'Favourites and blocks', group: 'Work', any: ['FavoriteManage'] },
  { to: '/overview', label: 'Overview', group: 'Money', any: ['MarginView'] },
  { to: '/ops', label: 'Operations', group: 'Money', any: ['ReportView'] },
  { to: '/value', label: 'Value', group: 'Money', any: ['ValueView'] },
  {
    to: '/reports/business-review',
    label: 'Business review',
    group: 'Money',
    any: ['BusinessReviewView'],
  },
  { to: '/compliance', label: 'Compliance', group: 'Compliance', any: ['ComplianceExport'] },
  {
    to: '/credentials/review',
    label: 'Credential review',
    group: 'Compliance',
    any: ['ClinicianManage'],
  },
  {
    to: '/credentials/expiring',
    label: 'Expiring credentials',
    group: 'Compliance',
    any: ['ClinicianView'],
  },
  { to: '/audit', label: 'Audit log', group: 'Compliance', any: ['AuditView'] },
  { to: '/facilities', label: 'Facilities', group: 'Setup', any: ['BaselineManage'] },
  { to: '/eligibility', label: 'Why not offered?', group: 'Work', any: ['EligibilityExplain'] },
  { to: '/messages', label: 'Messages', group: 'Messages', any: ['ShiftClaim'] },
  { to: '/text-messages', label: 'Text messages', group: 'Messages', any: ['ShiftClaim'] },
  {
    to: '/phone',
    label: "Clinician's phone",
    group: 'Messages',
    any: ['PhonePreview'],
    demo: true,
  },
  { to: '/notifications', label: 'Notifications', group: 'Messages', any: ['NotificationLogView'] },
  {
    to: '/settings/messages',
    label: 'Message templates',
    group: 'Messages',
    any: ['MessageTemplateManage'],
  },
  { to: '/float-pool', label: 'Float pool', group: 'Setup', any: ['FloatPoolManage'] },
  {
    to: '/settings/escalation',
    label: 'Escalation plan',
    group: 'Setup',
    any: ['EscalationManage'],
  },
]

export function Layout() {
  const { user, can, signOut, signedIn, loading } = useAuth()
  const { theme, toggle } = useTheme()
  const { pathname } = useLocation()
  const visible = LINKS.filter((l) => can(...l.any) || (l.demo && demoLoginEnabled()))
  const entries = navEntries(visible)
  const bleed = !signedIn && (pathname === '/' || pathname === '/login')
  return (
    <div className={bleed ? 'shell shell-bleed' : 'shell'}>
      <a className="skip" href="#main">
        Skip to content
      </a>
      <header className="top">
        <div className="top-inner">
          <Link to="/" className="brand">
            <img src="/logo.svg" alt="" width={28} height={28} />
            <span>Shift Marketplace</span>
          </Link>
          <nav className="nav" aria-label="Main">
            {signedIn && loading && <HeaderNavBones />}
            {entries.map((e) =>
              e.kind === 'link' ? (
                <NavLink key={e.link.to} to={e.link.to} end={matchesExactly(e.link, visible)}>
                  {e.link.label}
                </NavLink>
              ) : (
                <NavMenu key={e.label} label={e.label} links={e.links} visible={visible} />
              ),
            )}
          </nav>
          <div className="who">
            <button
              type="button"
              className="btn btn-icon theme-toggle"
              onClick={toggle}
              aria-label={theme === 'dark' ? 'Switch to light theme' : 'Switch to dark theme'}
              title={theme === 'dark' ? 'Switch to light theme' : 'Switch to dark theme'}
            >
              <Icon name={theme === 'dark' ? 'sun' : 'moon'} />
            </button>
            {!signedIn && pathname !== '/login' && (
              <Link to="/login" className="btn btn-sm btn-primary">
                Sign in
              </Link>
            )}
            {signedIn && loading && <UserChipBones />}
            {signedIn && user && (
              <>
                <span className="user-chip">
                  <Avatar name={user.displayName} />
                  <span className="user-meta">
                    <span className="user-name">{user.displayName}</span>
                    <span className="user-role">{humanize(user.role)}</span>
                  </span>
                </span>
                <Button className="btn-sm" onClick={signOut}>
                  Sign out
                </Button>
              </>
            )}
          </div>
        </div>
      </header>
      <main id="main">
        <Suspense fallback={<RouteSkeleton />}>
          <Outlet />
        </Suspense>
      </main>
      <Footer signedIn={signedIn} />
    </div>
  )
}
