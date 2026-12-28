import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { ConsentHistory } from './ConsentHistory'
import type { ConsentEvent } from '../lib/api'

const event = (over: Partial<ConsentEvent>): ConsentEvent => ({
  id: 'e1',
  granted: true,
  disclosureVersion: 'sms-2026-10',
  phone: '+12125550124',
  source: 'App',
  recordedTimestamp: '2026-10-12T15:30:00Z',
  ...over,
})

describe('ConsentHistory', () => {
  it('says what was decided, how and for which number', () => {
    render(
      <ConsentHistory
        events={[
          event({
            id: 'e2',
            granted: false,
            source: 'Keyword',
            recordedTimestamp: '2026-10-20T09:00:00Z',
          }),
          event({}),
        ]}
      />,
    )
    expect(screen.getByText('Turned off')).toBeTruthy()
    expect(screen.getByText('Turned on')).toBeTruthy()
    expect(screen.getByText('By replying to a text')).toBeTruthy()
    expect(screen.getByText('In the app')).toBeTruthy()
    expect(screen.getAllByText('(212) 555-0124')).toHaveLength(2)
  })

  it('has a plain empty state', () => {
    render(<ConsentHistory events={[]} />)
    expect(screen.getByText(/never been turned on/)).toBeTruthy()
  })
})
