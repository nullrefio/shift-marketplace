import { fireEvent, render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { PhoneFrame } from './PhoneFrame'
import type { Phone } from '../lib/api'

const phone: Phone = {
  clinicianId: 'c1',
  name: 'Casey Nurse',
  number: '+14695550123',
  optedIn: true,
  texts: [
    {
      id: 't1',
      fromClinician: false,
      body: 'Riverside: RN shift Mon 7a-7p. Reply YES to book',
      timestamp: '2026-10-27T13:00:00Z',
    },
    { id: 't2', fromClinician: true, body: 'YES', timestamp: '2026-10-27T13:01:00Z' },
  ],
  emails: [
    {
      id: 'e1',
      subject: 'New RN shift at Riverside',
      bodyText: 'Hi Casey, a shift',
      bodyHtml: null,
      timestamp: '2026-10-27T13:00:00Z',
    },
  ],
  pushes: [
    {
      id: 'p1',
      title: 'New RN shift',
      body: 'Riverside, 4 West',
      timestamp: '2026-10-27T13:00:00Z',
    },
  ],
}

describe('PhoneFrame', () => {
  it('shows the thread with both sides, and sends what is typed', () => {
    const onSend = vi.fn()
    render(<PhoneFrame phone={phone} onSend={onSend} />)
    expect(screen.getByText(/Reply YES to book/)).toBeTruthy()
    expect(screen.getByText('YES')).toBeTruthy()
    fireEvent.change(screen.getByLabelText('Text message'), { target: { value: ' yes ' } })
    fireEvent.click(screen.getByRole('button', { name: 'Send' }))
    expect(onSend).toHaveBeenCalledWith('yes')
  })

  it('does not send an empty text', () => {
    render(<PhoneFrame phone={phone} onSend={vi.fn()} />)
    expect((screen.getByRole('button', { name: 'Send' }) as HTMLButtonElement).disabled).toBe(true)
  })

  it('opens the inbox and the notifications', () => {
    render(<PhoneFrame phone={phone} onSend={vi.fn()} />)
    fireEvent.click(screen.getByRole('tab', { name: /Mail/ }))
    fireEvent.click(screen.getByRole('button', { name: /New RN shift at Riverside/ }))
    expect(screen.getByText('Hi Casey, a shift')).toBeTruthy()
    fireEvent.click(screen.getByRole('tab', { name: /Notifications/ }))
    expect(screen.getByText('Riverside, 4 West')).toBeTruthy()
  })

  it('has an empty state for a phone nothing has reached', () => {
    render(<PhoneFrame phone={{ ...phone, texts: [], emails: [], pushes: [] }} onSend={vi.fn()} />)
    expect(screen.getByText('No messages yet.')).toBeTruthy()
  })
})
