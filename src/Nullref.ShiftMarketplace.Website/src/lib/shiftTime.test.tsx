import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { ShiftWhen } from '../components/ShiftSummary'
import { reasonText } from './eligibility'
import { zoneAbbreviation } from './format'

/** Shift times are the facility's wall-clock times with the zone beside them; the browser's own zone must never change what is shown. */
describe('ShiftWhen', () => {
  it.each([
    ['America/Chicago', '2026-10-20T07:00:00', '2026-10-20T19:00:00', 'CDT'],
    ['America/Chicago', '2026-11-01T07:00:00', '2026-11-01T19:00:00', 'CST'], // clocks went back that night
    ['America/Phoenix', '2026-10-20T07:00:00', '2026-10-20T19:00:00', 'MST'], // Arizona has no daylight time
    ['America/Los_Angeles', '2026-07-01T07:00:00', '2026-07-01T19:00:00', 'PDT'],
  ])('%s %s shows its own zone %s', (timeZoneId, start, end, abbreviation) => {
    render(<ShiftWhen shift={{ start, end, timeZoneId }} />)

    const text = screen.getByText(/7:00 (AM|PM)/).textContent ?? ''
    expect(text).toContain('7:00 AM')
    expect(text).toContain('7:00 PM')
    expect(text).toContain(abbreviation)
  })

  it('shows an overnight shift as the night it starts to the morning it ends', () => {
    render(
      <ShiftWhen
        shift={{
          start: '2026-10-31T19:00:00',
          end: '2026-11-01T07:00:00',
          timeZoneId: 'America/Chicago',
        }}
      />,
    )

    expect(screen.getByText(/Sat Oct 31, 7:00 PM - 7:00 AM/)).toBeTruthy()
  })
})

describe('zoneAbbreviation', () => {
  it('follows daylight time by the date', () => {
    expect(zoneAbbreviation('America/Denver', '2026-07-01')).toBe('MDT')
    expect(zoneAbbreviation('America/Denver', '2026-12-01')).toBe('MST')
  })
})

describe('reasonText', () => {
  it('words an unmet requirement as its name, then the engine explanation', () => {
    expect(
      reasonText({
        requirement: 'UnitExperience',
        message: 'The shift needs 2 year(s) in Icu; the clinician has 1.',
      }),
    ).toBe('Unit experience: The shift needs 2 year(s) in Icu; the clinician has 1.')
  })

  it('humanizes multi-word requirement names', () => {
    expect(reasonText({ requirement: 'Overlap', message: 'Already booked.' })).toBe(
      'Overlap: Already booked.',
    )
  })
})
