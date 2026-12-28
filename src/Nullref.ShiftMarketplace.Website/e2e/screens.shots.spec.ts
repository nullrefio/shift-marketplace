import { mkdirSync } from 'node:fs'
import { join } from 'node:path'
import { devices, expect, test } from '@playwright/test'
import type { Page } from '@playwright/test'

/**
 * Screenshot capture for design review and debugging. NOT an assertion suite: it signs in as every kind of seeded user, walks each page
 * that role can reach (read-only, nothing is posted or claimed), and saves PNGs to `e2e-screenshots/` (git-ignored).
 *
 * Needs the API (E2E_API_URL, default http://localhost:6290), the website (E2E_BASE_URL, default http://localhost:5734, started by
 * Playwright when not set) and a database seeded by the MockData harness. Run it with `npm run test:e2e:screens`.
 *
 * Output: e2e-screenshots/<role>/<viewport>-<theme>--<NN>-<page>.png, desktop (1440x900 browser window) in light and dark.
 * Optional: E2E_SHOT_MOBILE=1 (also capture a Pixel 7 phone), E2E_SHOT_DIR (output folder), E2E_SHOT_ONLY (regex on the role name, e.g. "clinician|admin").
 */
const API = process.env.E2E_API_URL ?? 'http://localhost:6290'
const BASE_URL = process.env.E2E_BASE_URL ?? 'http://localhost:5734'
const PASSWORD = 'Demo-pass-2026'
const OUT = process.env.E2E_SHOT_DIR ?? join(process.cwd(), 'e2e-screenshots')
const ONLY = process.env.E2E_SHOT_ONLY ? new RegExp(process.env.E2E_SHOT_ONLY, 'i') : null

const VIEWPORTS = [
  { name: 'desktop', options: { viewport: { width: 1440, height: 900 }, deviceScaleFactor: 1 } },
  // Tablet width (768) is opt-in too: E2E_SHOT_TABLET=1.
  ...(process.env.E2E_SHOT_TABLET
    ? [
        {
          name: 'tablet',
          options: { viewport: { width: 768, height: 1024 }, deviceScaleFactor: 1 },
        },
      ]
    : []),
  // Phone shots are opt-in (E2E_SHOT_MOBILE=1): they are very tall and rarely what a desktop design review needs.
  ...(process.env.E2E_SHOT_MOBILE ? [{ name: 'mobile', options: devices['Pixel 7'] }] : []),
]
const THEMES = ['light', 'dark'] as const

/** Detail pages reached by following the first matching link from a list page. */
const DETAIL_LINKS = ['/shifts/', '/board/']

let clinicianEmailPromise: Promise<string> | null = null

/** The email of a seeded clinician: asks the API through the admin account, or uses E2E_CLINICIAN_EMAIL. */
function clinicianEmail(): Promise<string> {
  clinicianEmailPromise ??= (async () => {
    if (process.env.E2E_CLINICIAN_EMAIL) return process.env.E2E_CLINICIAN_EMAIL
    const login = await fetch(`${API}/api/v1/auth/login`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ email: 'admin@example.com', password: PASSWORD }),
    })
    expect(login.ok, 'admin login').toBeTruthy()
    const headers = { Authorization: `Bearer ${(await login.json()).accessToken}` }
    const list = await (await fetch(`${API}/api/v1/clinician`, { headers })).json()
    expect(list.length, 'the seeded database has clinicians').toBeGreaterThan(0)
    const detail = await (
      await fetch(`${API}/api/v1/clinician/${list[0].clinicianId}`, { headers })
    ).json()
    return detail.email as string
  })()
  return clinicianEmailPromise
}

const ACCOUNTS: { role: string; email: string | null }[] = [
  { role: 'admin', email: 'admin@example.com' },
  { role: 'scheduler', email: 'scheduler@example.com' },
  { role: 'account-manager', email: 'accounts@example.com' },
  { role: 'viewer', email: 'viewer@example.com' },
  { role: 'facility-manager', email: process.env.E2E_FACILITY_EMAIL ?? 'manager1@example.com' },
  { role: 'clinician', email: null }, // resolved from the seed at run time
]

function slug(path: string): string {
  const text = path
    .replace(/^\/+/, '')
    .replace(/[^a-zA-Z0-9]+/g, '-')
    .replace(/-+$/, '')
  return (text || 'home').slice(0, 40)
}

/** Pages that open on "Choose a facility" show nothing until something is picked: pick the first real option (two passes for dependent lists). */
async function chooseFirstOptions(page: Page) {
  for (let pass = 0; pass < 2; pass++) {
    const selects = page.locator('main select')
    for (let i = 0; i < (await selects.count()); i++) {
      const select = selects.nth(i)
      if ((await select.inputValue()) !== '') continue
      if ((await select.locator('option').count()) > 1) await select.selectOption({ index: 1 })
    }
    await page.waitForLoadState('networkidle')
  }
}

/** Waits for the page's data to load, then writes a full-page PNG with the next running number. */
function shooter(dir: string, prefix: string) {
  mkdirSync(dir, { recursive: true })
  let n = 0
  return async (page: Page, name: string) => {
    await page.waitForLoadState('networkidle')
    await chooseFirstOptions(page)
    await page.waitForTimeout(300)
    n += 1
    const file = `${prefix}--${String(n).padStart(2, '0')}-${slug(name)}.png`
    await page.screenshot({ path: join(dir, file), fullPage: true })
  }
}

for (const viewport of VIEWPORTS) {
  for (const theme of THEMES) {
    test(`signed out, ${viewport.name}, ${theme}`, async ({ browser }) => {
      const context = await browser.newContext({
        ...viewport.options,
        baseURL: BASE_URL,
        colorScheme: theme,
      })
      const page = await context.newPage()
      const shot = shooter(join(OUT, 'signed-out'), `${viewport.name}-${theme}`)
      for (const path of ['/', '/login', '/this-page-does-not-exist']) {
        await page.goto(path)
        await shot(page, path)
      }
      await context.close()
    })
  }
}

for (const account of ACCOUNTS) {
  if (ONLY && !ONLY.test(account.role)) continue
  for (const viewport of VIEWPORTS) {
    for (const theme of THEMES) {
      test(`${account.role}, ${viewport.name}, ${theme}`, async ({ browser }) => {
        test.setTimeout(180_000)
        const email = account.email ?? (await clinicianEmail())
        const context = await browser.newContext({
          ...viewport.options,
          baseURL: BASE_URL,
          colorScheme: theme,
        })
        const page = await context.newPage()
        const shot = shooter(join(OUT, account.role), `${viewport.name}-${theme}`)

        await page.goto('/login')
        await page.getByLabel('Email').fill(email)
        await page.getByLabel('Password').fill(PASSWORD)
        await page.getByRole('button', { name: 'Sign in' }).click()
        await expect(page.getByRole('button', { name: 'Sign out' })).toBeVisible()

        // Where this role lands, then every page its navigation offers.
        await shot(page, new URL(page.url()).pathname)
        // Long link lists fold into menus whose links exist only while open: open each in turn and collect.
        const hrefs = async () =>
          page
            .locator('nav[aria-label="Main"] a')
            .evaluateAll((anchors) => anchors.map((a) => a.getAttribute('href') ?? ''))
        const found = new Set<string>(await hrefs())
        const menus = page.locator('nav[aria-label="Main"] .nav-menu-btn')
        for (let i = 0; i < (await menus.count()); i++) {
          await menus.nth(i).click()
          for (const href of await hrefs()) found.add(href)
          await page.keyboard.press('Escape')
        }
        const links = [...found].filter(Boolean)
        const visited = new Set<string>([new URL(page.url()).pathname])
        for (const href of links) {
          if (visited.has(href)) continue
          visited.add(href)
          await page.goto(href)
          await shot(page, href)

          // A detail page for the first row of a list, where this page has one.
          for (const prefix of DETAIL_LINKS) {
            const detail = page.locator(`main a[href^="${prefix}"]`).first()
            if ((await detail.count()) === 0) continue
            const target = await detail.getAttribute('href')
            if (!target || visited.has(target)) continue
            visited.add(target)
            await page.goto(target)
            await shot(page, `${prefix}detail`)
            await page.goBack()
          }
        }
        await context.close()
      })
    }
  }
}
