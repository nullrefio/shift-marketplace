import { describe, expect, it } from 'vitest'
import {
  checkFile,
  credentialLabel,
  daysLeftText,
  MAX_FILE_BYTES,
  nextStep,
  urgency,
} from './onboarding'

describe('nextStep', () => {
  const steps = [
    { key: 'profile', required: true, done: true },
    { key: 'units', required: true, done: false },
    { key: 'availability', required: false, done: false },
    { key: 'credentials', required: true, done: false },
  ]
  it('opens the first required step still to do', () => {
    expect(nextStep(steps)).toBe('units')
  })
  it('falls back to an optional step, then to none', () => {
    expect(nextStep(steps.map((s) => (s.required ? { ...s, done: true } : s)))).toBe('availability')
    expect(nextStep(steps.map((s) => ({ ...s, done: true })))).toBeNull()
  })
})

describe('checkFile', () => {
  it('takes a PDF, PNG or JPEG up to 5 MB', () => {
    expect(checkFile({ name: 'bls.PDF', size: 1000 })).toBeNull()
    expect(checkFile({ name: 'card.jpeg', size: 1000 })).toBeNull()
  })
  it('refuses empty, large and other files', () => {
    expect(checkFile({ name: 'a.pdf', size: 0 })).toMatch(/empty/)
    expect(checkFile({ name: 'a.pdf', size: MAX_FILE_BYTES + 1 })).toMatch(/5 MB/)
    expect(checkFile({ name: 'a.docx', size: 10 })).toMatch(/PDF, PNG or JPEG/)
  })
})

describe('credentialLabel', () => {
  it('names a certification and a license', () => {
    expect(credentialLabel({ credentialType: 'Certification', certification: 'Bls' })).toBe(
      'BLS certification',
    )
    expect(credentialLabel({ credentialType: 'StateLicense', state: 'TX' })).toBe('TX license')
  })
})

describe('expiry wording', () => {
  it('says how long is left', () => {
    expect(daysLeftText(-1)).toBe('Expired 1 day ago')
    expect(daysLeftText(0)).toBe('Expires today')
    expect(daysLeftText(1)).toBe('1 day left')
    expect(daysLeftText(40)).toBe('40 days left')
  })
  it('flags what is expired or due within 30 days', () => {
    expect(urgency(-3)).toBe('expired')
    expect(urgency(30)).toBe('soon')
    expect(urgency(31)).toBe('later')
  })
})
