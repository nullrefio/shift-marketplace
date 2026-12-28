import { Link } from 'react-router-dom'
import { DEMO_ENTRY } from '../lib/demoAccounts'
import { Icon } from './Icon'
import type { IconName } from './Icon'

const AUDIENCES: { icon: IconName; title: string; body: string }[] = [
  {
    icon: 'briefcase',
    title: 'Per diem staffing agencies',
    body: 'Fill more shifts without a bigger scheduling desk, keep your margin and keep the client relationship.',
  },
  {
    icon: 'building',
    title: 'Hospitals and care facilities',
    body: 'Post a shift once and get a ranked, pre-credentialed shortlist, or let the first eligible clinician book it.',
  },
  {
    icon: 'stethoscope',
    title: 'Nurses and therapists',
    body: 'See only the shifts you qualify for, close to home, and claim one from your phone.',
  },
]

const FEATURES: { icon: IconName; label: string }[] = [
  { icon: 'shield', label: 'Credentials checked against the shift date' },
  { icon: 'swap', label: 'Escalation, float pool and instant book' },
  { icon: 'bell', label: 'Offers by app, text and email' },
  { icon: 'chart', label: 'Revenue, margin and savings in real time' },
  { icon: 'phone', label: 'Check in and get paid from the phone' },
  { icon: 'link', label: 'Credential Vault and Timesheets hand-off' },
]

/** The full footer for signed-out visitors: who the product is for, what it does, and the open API. */
function PublicFooter() {
  return (
    <>
      <div className="foot-grid">
        <div className="foot-about">
          <Link to="/" className="brand" aria-label="Shift Marketplace home">
            <img src="/logo.svg" alt="" width={28} height={28} />
            <span>Shift Marketplace</span>
          </Link>
          <p>
            A marketplace for single per diem shifts. Facilities post an open shift, and nearby,
            pre-credentialed nurses and therapists claim it with a tap.
          </p>
        </div>

        <div className="foot-col">
          <h2>Who it&rsquo;s for</h2>
          <ul className="foot-audience">
            {AUDIENCES.map((a) => (
              <li key={a.title}>
                <Icon name={a.icon} />
                <span>
                  <strong>{a.title}</strong>
                  {a.body}
                </span>
              </li>
            ))}
          </ul>
        </div>

        <div className="foot-col">
          <h2>What you get</h2>
          <ul className="foot-features">
            {FEATURES.map((f) => (
              <li key={f.label}>
                <Icon name={f.icon} size={18} />
                <span>{f.label}</span>
              </li>
            ))}
          </ul>
        </div>

        <nav className="foot-col" aria-label="Explore">
          <h2>Explore</h2>
          <ul>
            <li>
              <a href="/#audiences">Who it is for</a>
            </li>
            <li>
              <a href="/#how">How a shift gets filled</a>
            </li>
            <li>
              <a href="/#fill">Fill faster</a>
            </li>
            <li>
              <Link to={DEMO_ENTRY}>Try the live demo</Link>
            </li>
            <li>
              <Link to="/video">Watch the demo video</Link>
            </li>
          </ul>
          <h2 className="foot-subhead">Developers</h2>
          <ul>
            <li>
              <a href="/api/swagger" target="_blank" rel="noopener noreferrer">
                <Icon name="code" size={16} />
                Open API<span className="sr-only"> (opens in a new tab)</span>
              </a>
            </li>
          </ul>
          <p className="foot-note">
            A documented REST API for shifts, bookings, eligibility and reporting.
          </p>
        </nav>
      </div>

      <div className="foot-fine">
        <p>Pay, billing and payroll are handled by Timesheets.</p>
        <p>
          &copy; {new Date().getFullYear()}{' '}
          <a href="https://nullref.io" target="_blank" rel="noopener noreferrer">
            Nullref.io
            <span className="sr-only"> (opens in a new tab)</span>
          </a>
          . All rights reserved.
        </p>
      </div>
    </>
  )
}

/** Once signed in the app is a tool, so the footer shrinks to the disclaimer and the API link. */
function CompactFooter() {
  return (
    <p className="foot-compact">
      Pay, billing and payroll are handled by Timesheets.{' '}
      <a href="/api/swagger" target="_blank" rel="noopener noreferrer">
        Open API<span className="sr-only"> (opens in a new tab)</span>
      </a>
    </p>
  )
}

export function Footer({ signedIn }: { signedIn: boolean }) {
  return (
    <footer className="foot">
      <div className="foot-inner">{signedIn ? <CompactFooter /> : <PublicFooter />}</div>
    </footer>
  )
}
