import { useState } from 'react'
import type { FormEvent } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/auth'
import { ApiError } from '../lib/api'
import { Button, Field } from '../components/ui'
import {
  DEFAULT_DEMO_ACCOUNT,
  DEMO_ACCOUNTS,
  DEMO_PASSWORD,
  demoLoginEnabled,
} from '../lib/demoAccounts'

export default function Login() {
  const { signIn, signedIn } = useAuth()
  const navigate = useNavigate()
  const location = useLocation()
  const from = (location.state as { from?: string } | null)?.from ?? '/'
  const demo = demoLoginEnabled()
  const [email, setEmail] = useState(demo ? DEFAULT_DEMO_ACCOUNT.email : '')
  const [password, setPassword] = useState(demo ? DEMO_PASSWORD : '')
  const [error, setError] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)

  if (signedIn) return <Navigate to={from} replace />

  async function submit(event: FormEvent) {
    event.preventDefault()
    setBusy(true)
    setError(null)
    try {
      await signIn(email.trim(), password)
      navigate(from, { replace: true })
    } catch (e) {
      setError(e instanceof ApiError ? e.message : 'Could not reach the server. Try again.')
    } finally {
      setBusy(false)
    }
  }

  return (
    <div className="auth">
      <div className="stack narrow">
        <h1>Sign in</h1>
        <section className="panel" aria-label="Sign in">
          <form onSubmit={submit}>
            <div className="panel-body stack">
              <Field label="Email">
                {(id) => (
                  <input
                    id={id}
                    type="email"
                    autoComplete="username"
                    required
                    value={email}
                    onChange={(e) => setEmail(e.target.value)}
                  />
                )}
              </Field>
              <Field label="Password">
                {(id) => (
                  <input
                    id={id}
                    type="password"
                    autoComplete="current-password"
                    required
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                  />
                )}
              </Field>
              {error && (
                <p role="alert" className="state state-error">
                  {error}
                </p>
              )}
            </div>
            <div className="form-actions">
              <Button type="submit" variant="primary" className="btn-sm" busy={busy}>
                Sign in
              </Button>
            </div>
          </form>
        </section>
        {demo && (
          <section className="panel" aria-labelledby="demo-title">
            <div className="panel-head">
              <div>
                <h2 id="demo-title">Demo accounts</h2>
                <p>
                  Filled in for you. Pick a role to see the platform from that seat; they all use
                  the same demo password.
                </p>
              </div>
            </div>
            <ul className="list panel-body">
              {DEMO_ACCOUNTS.map((account) => (
                <li key={account.email} className="row row-between demo-row">
                  <span>
                    <strong>{account.role}</strong>
                    <br />
                    <small className="muted">{account.blurb}</small>
                  </span>
                  <Button
                    aria-pressed={email === account.email}
                    onClick={() => {
                      setEmail(account.email)
                      setPassword(DEMO_PASSWORD)
                    }}
                  >
                    Use
                  </Button>
                </li>
              ))}
            </ul>
          </section>
        )}
      </div>
    </div>
  )
}
