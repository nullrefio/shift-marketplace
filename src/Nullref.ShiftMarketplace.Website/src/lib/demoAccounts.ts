/**
 * Seeded demo accounts (see MockDataGenerator). Every account shares one password. The sign-in page only
 * offers them in dev builds, or when a build sets VITE_DEMO_LOGIN=true, so a real deployment never advertises them.
 */
export const DEMO_PASSWORD = 'Demo-pass-2026'

/** The seed's demo nurse (MockDataDemo.DemoClinicianEmail). */
export const DEMO_CLINICIAN_EMAIL = 'demo.nurse@example.com'

export interface DemoAccount {
  email: string
  role: string
  blurb: string
}

export const DEMO_ACCOUNTS: DemoAccount[] = [
  {
    email: 'admin@example.com',
    role: 'Agency admin',
    blurb: 'The executive view: fill rate, margin and every facility.',
  },
  {
    email: 'scheduler@example.com',
    role: 'Scheduler',
    blurb: 'Posts shifts and works the fill board.',
  },
  {
    email: 'accounts@example.com',
    role: 'Account manager',
    blurb: 'Facility relationships, rates and reports.',
  },
  {
    email: 'manager5@example.com',
    role: 'Facility manager',
    blurb: 'Cedar Ridge Health, posting shifts and choosing who works them.',
  },
  {
    email: DEMO_CLINICIAN_EMAIL,
    role: 'ICU nurse',
    blurb: 'A clinician on a phone: shifts nearby, offers by text, check-in and pay.',
  },
]

export const DEFAULT_DEMO_ACCOUNT = DEMO_ACCOUNTS[0]

export function demoLoginEnabled(): boolean {
  return import.meta.env.DEV || import.meta.env.VITE_DEMO_LOGIN === 'true'
}

/** `?freeze=1` in a demo build: polling and animations hold still so a recorded number does not change mid-shot (the phone poll still runs). */
/** Where "try the demo" links go: the one-click picker in a demo build, the sign-in page otherwise. */
export const DEMO_ENTRY = demoLoginEnabled() ? '/demo' : '/login'

export function demoFrozen(): boolean {
  if (!demoLoginEnabled() || typeof window === 'undefined') return false
  try {
    return new URLSearchParams(window.location.search).get('freeze') === '1'
  } catch {
    return false
  }
}
