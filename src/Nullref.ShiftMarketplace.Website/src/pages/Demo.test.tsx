import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MemoryRouter, Route, Routes } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import { DEMO_ACCOUNTS, DEMO_PASSWORD } from '../lib/demoAccounts'
import Demo from './Demo'

const signIn = vi.fn().mockResolvedValue(undefined)
vi.mock('../auth/auth', () => ({ useAuth: () => ({ signIn }) }))

function mount() {
  return render(
    <MemoryRouter initialEntries={['/demo']}>
      <Routes>
        <Route path="/demo" element={<Demo />} />
        <Route path="/" element={<p>home</p>} />
      </Routes>
    </MemoryRouter>,
  )
}

describe('Demo', () => {
  it('offers every demo persona without showing the password', () => {
    mount()
    for (const account of DEMO_ACCOUNTS)
      expect(
        screen.getByRole('button', { name: `Sign in as ${account.role.toLowerCase()}` }),
      ).toBeVisible()
    expect(screen.queryByText(DEMO_PASSWORD)).toBeNull()
  })

  it('signs in with one click and goes home', async () => {
    mount()
    await userEvent.click(screen.getByRole('button', { name: 'Sign in as icu nurse' }))
    expect(signIn).toHaveBeenCalledWith('demo.nurse@example.com', DEMO_PASSWORD)
    expect(await screen.findByText('home')).toBeVisible()
  })
})
