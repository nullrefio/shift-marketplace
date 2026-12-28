import { render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { MessageDialog } from './MessageDialog'
import { ApiError, type OutboxMessage } from '../lib/api'

const base: OutboxMessage = {
  outboxMessageId: '1',
  kind: 'ShiftOffered',
  channel: 'Email',
  status: 'Delivered',
  toAddress: 'casey@example.com',
  subject: 'New RN shift',
  bodyText: 'Hi Casey',
  bodyHtml: '<p>Hi Casey</p>',
  queuedUtc: '2026-10-20T12:00:00',
  sentUtc: '2026-10-20T12:01:00',
  deliveredUtc: '2026-10-20T12:01:08',
}

describe('MessageDialog', () => {
  it('shows an email in a frame with no permissions at all', () => {
    render(<MessageDialog open message={base} onClose={vi.fn()} />)
    const frame = screen.getByTitle('Email as received')
    expect(frame.getAttribute('sandbox')).toBe('')
    expect(frame.getAttribute('srcdoc')).toBe('<p>Hi Casey</p>')
    expect(screen.getByText('casey@example.com')).toBeTruthy()
  })

  it('shows a text as a bubble and says when a held text will go', () => {
    render(
      <MessageDialog
        open
        message={{
          ...base,
          channel: 'Sms',
          status: 'Queued',
          bodyHtml: null,
          bodyText: 'Riverside: RN shift Mon Oct 26 7a-7p',
          notBeforeUtc: '2026-10-21T13:00:00',
          deliveredUtc: null,
          sentUtc: null,
        }}
        onClose={vi.fn()}
      />,
    )
    expect(screen.getByText('Riverside: RN shift Mon Oct 26 7a-7p').className).toContain(
      'sms-bubble',
    )
    expect(screen.getByText('Held until')).toBeTruthy()
  })

  it('shows a loading state, and an error if the message cannot be opened', () => {
    const { rerender } = render(<MessageDialog open loading onClose={vi.fn()} />)
    expect(screen.getByText(/Loading message/)).toBeTruthy()
    rerender(<MessageDialog open error={new ApiError(404, 'Not found')} onClose={vi.fn()} />)
    expect(screen.getByRole('alert').textContent).toContain('Not found')
  })
})
