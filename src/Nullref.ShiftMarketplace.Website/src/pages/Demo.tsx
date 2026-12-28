import { useState } from 'react'
import { Navigate, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/auth'
import { ApiError } from '../lib/api'
import { Button } from '../components/ui'
import { DEMO_ACCOUNTS, DEMO_PASSWORD, demoLoginEnabled } from '../lib/demoAccounts'

/** One-click demo sign-in: pick who to be. The password never appears on screen. Only in a demo build. */
export default function Demo() {
  const { signIn } = useAuth()
  const navigate = useNavigate()
  const [busyEmail, setBusyEmail] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)

  if (!demoLoginEnabled()) return <Navigate to="/login" replace />

  async function enter(email: string) {
    setBusyEmail(email)
    setError(null)
    try {
      await signIn(email, DEMO_PASSWORD)
      navigate('/', { replace: true })
    } catch (e) {
      setError(
        e instanceof ApiError && e.status === 401
          ? 'That demo account is not in this database. Re-run the mock data seed, then try again.'
          : e instanceof ApiError
            ? e.message
            : 'Could not reach the server. Try again.',
      )
    } finally {
      setBusyEmail(null)
    }
  }

  return (
    <div className="auth">
      <div className="demo">
        <h1 className="demo-title">Try Shift Marketplace</h1>
        <p className="muted demo-lead">
          Pick who you want to be. You are signed in with one click.
        </p>
        {error && (
          <p role="alert" className="state state-error">
            {error}
          </p>
        )}
        <ul className="demo-grid" aria-label="Who to sign in as">
          {DEMO_ACCOUNTS.map((account) => (
            <li key={account.email} className="demo-card">
              <div className="demo-card-text">
                <strong>{account.role}</strong>
                <small className="muted">{account.blurb}</small>
              </div>
              <Button
                variant="primary"
                className="btn-sm"
                busy={busyEmail === account.email}
                disabled={busyEmail !== null}
                aria-label={`Sign in as ${account.role.toLowerCase()}`}
                data-demo={`persona-${account.role.toLowerCase().replace(/[^a-z]+/g, '-')}`}
                onClick={() => void enter(account.email)}
              >
                Sign in
              </Button>
            </li>
          ))}
        </ul>
      </div>
    </div>
  )
}
