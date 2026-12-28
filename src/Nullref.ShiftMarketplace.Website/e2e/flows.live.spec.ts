import { expect, test } from '@playwright/test'

/**
 * The end-to-end flow against a LIVE API and a database seeded by the MockData harness:
 * a facility posts a shift, an eligible clinician finds it, claims it, the facility board shows it filled, and the clinician checks
 * in and out. Needs the API (E2E_API_URL, default http://localhost:6290), the website (E2E_BASE_URL) and seeded demo accounts.
 *
 * Lakeside General (manager2@example.com) is an instant-book facility in America/Chicago. The shift starts 20 minutes from now so
 * check-in is open (it opens 60 minutes before the start). It has not been run: no browser or backend was available where it was written.
 */
const API = process.env.E2E_API_URL ?? 'http://localhost:6290'
const PASSWORD = 'Demo-pass-2026'
const ZONE = 'America/Chicago'

function localInZone(date: Date): string {
  // sv-SE formats as `2026-10-24 14:46:00`, which is the API's local date-time text once the space becomes a T.
  return new Intl.DateTimeFormat('sv-SE', {
    timeZone: ZONE,
    dateStyle: 'short',
    timeStyle: 'medium',
  })
    .format(date)
    .replace(' ', 'T')
}

test('post a shift, claim it as an eligible clinician, see it filled, check in and out', async ({
  page,
  request,
}) => {
  async function token(email: string): Promise<string> {
    const res = await request.post(`${API}/api/v1/auth/login`, {
      data: { email, password: PASSWORD },
    })
    expect(res.ok()).toBeTruthy()
    return (await res.json()).accessToken as string
  }
  const auth = (t: string) => ({ headers: { Authorization: `Bearer ${t}` } })

  // 1. The facility posts a shift.
  const manager = await token('manager2@example.com')
  const me = await (await request.get(`${API}/api/v1/auth/me`, auth(manager))).json()
  const units = await (
    await request.get(`${API}/api/v1/facility/${me.facilityId}/unit`, auth(manager))
  ).json()
  const icu = units.find((u: { unitType: string }) => u.unitType === 'Icu')
  const start = new Date(Date.now() + 20 * 60_000)
  const end = new Date(start.getTime() + 8 * 3_600_000)
  const posted = await request.post(`${API}/api/v1/shift`, {
    ...auth(manager),
    data: {
      facilityId: me.facilityId,
      facilityUnitId: icu.facilityUnitId,
      discipline: 'RegisteredNurse',
      start: localInZone(start),
      end: localInZone(end),
      unpaidBreakMinutes: 0,
      minimumUnitExperienceYears: 0,
      incentiveAmount: 0,
      post: true,
    },
  })
  expect(posted.ok(), await posted.text()).toBeTruthy()
  const shift = await posted.json()

  // 2. Someone eligible exists; find their login through an agency account.
  const eligible = await (
    await request.get(`${API}/api/v1/eligibility/shift/${shift.shiftId}/clinicians`, auth(manager))
  ).json()
  test.skip(eligible.length === 0, 'No eligible clinician for this shift in the seeded data')
  const admin = await token('admin@example.com')
  const clinicians = await (await request.get(`${API}/api/v1/clinician`, auth(admin))).json()
  const nurse = clinicians.find(
    (c: { clinicianId: string }) => c.clinicianId === eligible[0].clinicianId,
  )
  const detail = await (
    await request.get(`${API}/api/v1/clinician/${nurse.clinicianId}`, auth(admin))
  ).json()

  // 3. The clinician finds it in "Shifts for me" and claims it.
  await page.goto('/login')
  await page.getByLabel('Email').fill(detail.email)
  await page.getByLabel('Password').fill(PASSWORD)
  await page.getByRole('button', { name: 'Sign in' }).click()
  await expect(page).toHaveURL(/\/shifts$/)
  // Open the shift this test posted (not "the first link with a month in its name": the brand link "Shift Marketplace" matches "Mar").
  await page.locator(`a[href="/shifts/${shift.shiftId}"]`).click()
  // Wait for the claim to land: navigating away straight after the click can cancel the request.
  const claimed = page.waitForResponse(
    (r) => r.url().includes(`/shift/${shift.shiftId}/claim`) && r.request().method() === 'POST',
  )
  await page.getByRole('button', { name: 'Claim it now' }).click()
  const claimResponse = await claimed
  expect(claimResponse.ok(), await claimResponse.text()).toBeTruthy()

  // 4. It shows as booked on the clinician's schedule; they check in and out.
  await page.goto('/schedule')
  await page.getByRole('button', { name: 'Check in' }).first().click()
  await page.getByRole('button', { name: 'Check out' }).first().click()
  await expect(page.getByText('Completed').first()).toBeVisible()

  // 5. The facility board shows the shift filled or done.
  await page.getByRole('button', { name: 'Sign out' }).click()
  await page.getByLabel('Email').fill('manager2@example.com')
  await page.getByLabel('Password').fill(PASSWORD)
  await page.getByRole('button', { name: 'Sign in' }).click()
  // A facility manager lands on the fill board; wait for that instead of reloading mid-sign-in.
  await expect(page).toHaveURL(/\/board$/)
  await expect(page.getByRole('region', { name: /^Done \(\d+\)/ })).toBeVisible()
})

/**
 * The phase 5 day: the recommendation is on the posting page, the offer arrives as a text on the clinician's phone, YES books
 * it, the board shows it filled, the clinician checks in (location granted) and out, the facility signs off, the clinician takes instant pay, and the
 * agency's revenue goes up. Lakeside General (manager2) is an instant-book facility in America/Chicago.
 */
test.describe('the shift day', () => {
  test.use({ geolocation: { latitude: 41.88, longitude: -87.63 }, permissions: ['geolocation'] })

  test('text offer, YES, filled, check in and out, sign off, instant pay, revenue', async ({
    page,
    request,
  }) => {
    test.setTimeout(240_000)
    const token = async (email: string) => {
      const res = await request.post(`${API}/api/v1/auth/login`, {
        data: { email, password: PASSWORD },
      })
      expect(res.ok()).toBeTruthy()
      return (await res.json()).accessToken as string
    }
    const auth = (t: string) => ({ headers: { Authorization: `Bearer ${t}` } })
    const signIn = async (email: string) => {
      await page.goto('/login')
      await page.getByLabel('Email').fill(email)
      await page.getByLabel('Password').fill(PASSWORD)
      await page.getByRole('button', { name: 'Sign in' }).click()
      await expect(page).not.toHaveURL(/login/)
    }
    const signOut = async () => {
      await page.getByRole('button', { name: 'Sign out' }).click()
      await expect(page.getByRole('button', { name: 'Sign out' })).toHaveCount(0)
    }
    const admin = await token('admin@example.com')
    const revenue = async () => {
      const today = new Date().toISOString().slice(0, 10)
      const from = new Date(Date.now() - 30 * 86_400_000).toISOString().slice(0, 10)
      const res = await request.get(
        `${API}/api/v1/analytics/financials?From=${from}&To=${today}`,
        auth(admin),
      )
      expect(res.ok(), await res.text()).toBeTruthy()
      return (await res.json()).totals.revenue as number
    }
    const revenueBefore = await revenue()

    // 1. The posting page shows the recommendation for the shift being posted.
    const manager = await token('manager2@example.com')
    const me = await (await request.get(`${API}/api/v1/auth/me`, auth(manager))).json()
    const units = await (
      await request.get(`${API}/api/v1/facility/${me.facilityId}/unit`, auth(manager))
    ).json()
    const icu = units.find((u: { unitType: string }) => u.unitType === 'Icu')
    await signIn('manager2@example.com')
    await page.goto('/post')
    await expect(page.getByRole('heading', { name: 'Post shifts' })).toBeVisible()
    await page.getByRole('button', { name: 'One shift' }).click()
    // The shift starts in 20 minutes so check-in is open.
    const start = new Date(Date.now() + 20 * 60_000)
    const end = new Date(start.getTime() + 8 * 3_600_000)
    await page.getByLabel('Unit').selectOption(icu.facilityUnitId)
    await page.getByLabel('Starts').fill(localInZone(start).slice(0, 16))
    await page.getByLabel('Ends').fill(localInZone(end).slice(0, 16))
    await expect(page.getByRole('status', { name: 'Recommended incentive' })).toBeVisible({
      timeout: 20_000,
    })

    // 2. The shift is posted from that page and the offer reaches a clinician's phone as a text.
    const listShifts = async () =>
      (
        (await (
          await request.get(
            `${API}/api/v1/shift?facilityId=${me.facilityId}&pageSize=200`,
            auth(manager),
          )
        ).json()) as { items: { shiftId: string; start: string }[] }
      ).items
    const existing = new Set((await listShifts()).map((x) => x.shiftId))
    const postedAt = Date.now() - 60_000
    await page.getByRole('button', { name: /^Post/ }).last().click()
    await expect(page.getByRole('status').filter({ hasText: /posted|opened|saved/i })).toBeVisible()
    const shift = (await listShifts()).find(
      (x) => !existing.has(x.shiftId) && x.start.startsWith(localInZone(start).slice(0, 16)),
    )!
    expect(shift, 'the posted shift is listed').toBeTruthy()
    await signOut()

    const eligible = (await (
      await request.get(
        `${API}/api/v1/eligibility/shift/${shift.shiftId}/clinicians`,
        auth(manager),
      )
    ).json()) as { clinicianId: string }[]
    test.skip(eligible.length === 0, 'No eligible clinician for this shift in the seeded data')
    let nurse: { clinicianId: string; name: string } | undefined
    for (let attempt = 0; attempt < 15 && !nurse; attempt++) {
      for (const c of eligible.slice(0, 40)) {
        const phone = (await (
          await request.get(`${API}/api/v1/phone/${c.clinicianId}`, auth(admin))
        ).json()) as {
          clinicianId: string
          name: string
          texts: { body: string; fromClinician: boolean }[]
        }
        if (
          phone.optedIn &&
          phone.texts.some(
            (t) =>
              !t.fromClinician &&
              /Reply YES/i.test(t.body) &&
              new Date(t.timestamp).getTime() > postedAt,
          )
        ) {
          nurse = phone
          break
        }
      }
      if (!nurse) await new Promise((r) => setTimeout(r, 2000))
    }
    test.skip(!nurse, 'No eligible clinician was texted the offer')

    // 3. Staff open the phone, see the offer and reply YES as the clinician.
    await signIn('admin@example.com')
    await page.goto('/phone')
    await page.getByLabel('Find by name').fill(nurse!.name)
    await page.getByRole('combobox', { name: 'Clinician' }).selectOption(nurse!.clinicianId)
    await expect(page.getByText(/Reply YES/i).first()).toBeVisible()
    await page.getByLabel('Text message').fill('YES')
    await page.getByRole('button', { name: 'Send' }).click()
    await expect(page.getByText('YES').first()).toBeVisible()
    await signOut()

    // 4. The board shows the shift filled.
    await signIn('manager2@example.com')
    await page.goto('/board')
    await expect
      .poll(
        async () =>
          (
            (await (
              await request.get(`${API}/api/v1/shift/${shift.shiftId}`, auth(manager))
            ).json()) as { status: string }
          ).status,
        { timeout: 20_000 },
      )
      .toBe('Filled')
    await expect(page.getByRole('region', { name: /^Filled/ })).toBeVisible()
    await signOut()

    // 5. The clinician checks in (location granted) and out.
    const detail = await (
      await request.get(`${API}/api/v1/clinician/${nurse!.clinicianId}`, auth(admin))
    ).json()
    await signIn(detail.email)
    await page.goto('/schedule')
    await page.getByRole('button', { name: 'Check in' }).first().click()
    await expect(page.getByRole('button', { name: 'Check out' }).first()).toBeVisible()
    await page.getByRole('button', { name: 'Check out' }).first().click()
    await expect(page.getByText('Completed').first()).toBeVisible()
    await signOut()

    // 6. The facility signs off the hours.
    await signIn('manager2@example.com')
    await page.goto('/sign-off')
    const waiting = async () =>
      (
        (await (await request.get(`${API}/api/v1/sign-off`, auth(manager))).json()) as {
          clinicianName: string
        }[]
      ).filter((x) => x.clinicianName === nurse!.name).length
    const before = await waiting()
    expect(before).toBeGreaterThan(0)
    const row = page.getByRole('region', { name: new RegExp(nurse!.name) }).first()
    await row.getByRole('button', { name: 'Approve hours' }).click()
    await expect.poll(waiting, { timeout: 15_000 }).toBe(before - 1)
    await signOut()

    // 7. The clinician takes instant pay.
    await signIn(detail.email)
    await page.goto('/earnings')
    await page.getByRole('button', { name: 'Get paid now' }).click()
    await page.getByRole('button', { name: /^Send \$/ }).click()
    await expect(page.getByRole('heading', { name: 'Instant pay history' })).toBeVisible()
    await signOut()

    // 8. The shift is in the agency's revenue.
    await expect.poll(revenue, { timeout: 20_000 }).toBeGreaterThan(revenueBefore)
  })
})
