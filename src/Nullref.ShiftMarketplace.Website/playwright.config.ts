import { defineConfig, devices } from '@playwright/test'

/**
 * Projects:
 *  - `live` runs against the real API and a seeded database (see e2e/live.spec.ts for the variables it needs).
 */
export default defineConfig({
  testDir: './e2e',
  fullyParallel: false,
  forbidOnly: !!process.env.CI,
  retries: process.env.CI ? 1 : 0,
  reporter: [['list']],
  use: {
    baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:5734',
    trace: 'retain-on-failure',
    ...devices['Pixel 7'],
    // Point at an existing Chromium (e.g. a container's) instead of the one `playwright install` downloads.
    launchOptions: { executablePath: process.env.E2E_CHROMIUM_PATH || undefined },
  },
  projects: [
    { name: 'live', testMatch: /.*\.live\.spec\.ts/ },
    // Opt-in: `npm run test:e2e:screens`. Writes PNGs to the git-ignored e2e-screenshots/ folder; asserts nothing.
    { name: 'screenshots', testMatch: /.*\.shots\.spec\.ts/ },
  ],
  webServer: process.env.E2E_BASE_URL
    ? undefined
    : {
        command: 'npm run dev',
        url: 'http://localhost:5734',
        reuseExistingServer: true,
        timeout: 60_000,
      },
})
