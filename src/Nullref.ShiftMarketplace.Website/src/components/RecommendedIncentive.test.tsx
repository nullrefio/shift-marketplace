import { fireEvent, render, screen } from '@testing-library/react'
import { describe, expect, it, vi } from 'vitest'
import { RecommendationNote } from './RecommendedIncentive'
import type { IncentiveRecommendation } from '../lib/api'

const rec = (patch: Partial<IncentiveRecommendation>): IncentiveRecommendation => ({
  incentiveAmount: 25,
  basis: 'Facility',
  sampleSize: 40,
  withSampleSize: 10,
  withoutSampleSize: 12,
  meetsTarget: true,
  summary: 'Add $25: 90% of 10 similar shifts. Based on 40 similar shifts at Cedar Ridge Health.',
  ...patch,
})

describe('RecommendationNote', () => {
  it('shows the amount and its evidence, and applies it in one click', () => {
    const onApply = vi.fn()
    render(
      <RecommendationNote recommendation={rec({})} current={0} firstOfMany onApply={onApply} />,
    )
    expect(screen.getByText('Recommended: $25.00')).toBeTruthy()
    expect(screen.getByText(/Based on 40 similar shifts at Cedar Ridge Health/)).toBeTruthy()
    expect(screen.getByText(/first shift in the week/)).toBeTruthy()
    fireEvent.click(screen.getByRole('button', { name: 'Apply recommendation' }))
    expect(onApply).toHaveBeenCalledWith(25)
  })

  it('offers nothing to apply when none is needed, or it is already applied', () => {
    const none = rec({ incentiveAmount: 0, summary: 'No incentive needed: 92% filled.' })
    const { rerender } = render(
      <RecommendationNote
        recommendation={none}
        current={0}
        firstOfMany={false}
        onApply={() => {}}
      />,
    )
    expect(screen.getByText('Recommended: no incentive')).toBeTruthy()
    expect(screen.queryByRole('button')).toBeNull()
    rerender(
      <RecommendationNote
        recommendation={rec({})}
        current={25}
        firstOfMany={false}
        onApply={() => {}}
      />,
    )
    expect(screen.queryByRole('button')).toBeNull()
  })

  it('says when the rate card is all there is', () => {
    render(
      <RecommendationNote
        recommendation={rec({
          basis: 'RateCard',
          incentiveAmount: 0,
          summary: 'Not enough similar shifts yet.',
        })}
        current={0}
        firstOfMany={false}
        onApply={() => {}}
      />,
    )
    expect(screen.getByText('Rate card: no incentive')).toBeTruthy()
  })
})
