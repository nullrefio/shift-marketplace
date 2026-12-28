import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { EscalationSteps } from './EscalationTimeline'
import type { EscalationTimelineItem } from '../lib/api'

const item = (patch: Partial<EscalationTimelineItem>): EscalationTimelineItem => ({
  kind: 'step',
  label: 'Step',
  done: true,
  ...patch,
})

describe('EscalationSteps', () => {
  it('shows what ran with who it reached, and what is still planned', () => {
    render(
      <EscalationSteps
        items={[
          item({ kind: 'posted', label: 'Posted', at: '2026-10-14T18:00:00Z' }),
          item({
            label: 'Offered to favourites',
            audienceCount: 3,
            detail: 'Offered to 3 favourite clinicians',
            at: '2026-10-14T18:00:00Z',
          }),
          item({ label: 'Incentive added', done: false, at: '2026-10-20T00:00:00Z' }),
        ]}
      />,
    )
    expect(screen.getByText('Offered to favourites')).toBeTruthy()
    expect(screen.getByText(/3 reached/)).toBeTruthy()
    expect(screen.getByText(/Planned for/)).toBeTruthy()
  })

  it('marks a planned step in words, not only by its look', () => {
    render(
      <EscalationSteps
        items={[item({ label: 'Agency team alerted', done: false, at: '2026-10-20T06:00:00Z' })]}
      />,
    )
    expect(
      screen.getByText(/Planned for [A-Z][a-z]{2} \d{1,2}(, \d{4})?, \d{1,2}:\d{2} [AP]M/),
    ).toBeTruthy()
  })
})
