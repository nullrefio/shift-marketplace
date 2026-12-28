import { go, settle, sleep, glide, moveTo, clickOn, maybeClick, smoothScroll, apiGet, BASE } from './lib.mjs';

// Each scene: { persona, secs, phone?, prep?, run }. prep loads the page without recording; run is what the viewer sees.
// Records are looked up by name through the API at capture time, never by id. `WRITES` scenes change data: run them last, in story order.
export const WRITES = ['s8', 's9', 's10', 's13', 's14', 's15', 's16', 's17', 's5']; // story order; s8 shows the offer, s9 books it, s10 shows it filled

const fmt = (d) => d.toISOString().slice(0, 10);
const bring = async (page, loc, wait = 900) => { // scroll a target into the middle of the screen, smoothly, while recording
  const b = await loc.first().boundingBox();
  if (!b) return;
  const vh = page.viewportSize().height;
  await smoothScroll(page, b.y - vh / 2 + b.height / 2, 24);
  await sleep(wait);
};
const nurse = async () => { // the persona C nurse, by her fixed demo login
  const c = (await apiGet('S', '/clinician')).find((x) => x.email === 'demo.nurse@example.com');
  if (!c) throw new Error('the demo nurse is not in the seed: re-seed first');
  return c;
};
const openPhone = async (page) => {
  const c = await nurse();
  await go(page, '/phone');
  await page.getByLabel('Find by name').fill(`${c.firstName} ${c.lastName}`);
  await sleep(500);
  await page.getByRole('combobox', { name: 'Clinician' }).selectOption(c.clinicianId);
  await settle(page, 600);
};
const dialog = (page) => page.getByRole('dialog');
const heading = (page, name) => page.getByRole('heading', { name }).first();
const cedar = async (persona) => (await apiGet(persona, '/facility')).find((f) => f.name === 'Cedar Ridge Health');
// The story's open shift: Cedar Ridge Health, ICU, the 19:00 night posted at the seed (the earliest one still open).
const nightShift = async (persona) => {
  const f = await cedar(persona);
  const today = fmt(new Date());
  const to = fmt(new Date(Date.now() + 6 * 864e5));
  const page = await apiGet(persona, `/shift?facilityId=${f.facilityId}&from=${today}&to=${to}&pageSize=200`);
  const found = page.items.filter((x) => x.status === 'Open' && x.unitName === 'ICU' && x.start.slice(11, 13) === '19').sort((a, b) => a.start.localeCompare(b.start))[0];
  if (!found) throw new Error('the open Cedar Ridge Health ICU night is not in the seed: re-seed first');
  return found;
};

export const scenes = {
  // ---- Insight (agency admin) ------------------------------------------
  s2: {
    persona: 'A', secs: 10,
    prep: async ({ page }) => { await go(page, '/overview'); },
    run: async ({ page }) => {
      await glide(page, 700, 300); await sleep(500);
      const tiles = page.locator('[data-demo^="kpi-"]');
      for (let i = 0; i < Math.min(await tiles.count(), 4); i++) { await moveTo(page, tiles.nth(i)); await sleep(1100); }
      await smoothScroll(page, 260); await sleep(900);
    },
  },
  s3: {
    persona: 'A', secs: 9,
    prep: async ({ page }) => { await go(page, '/overview'); },
    run: async ({ page }) => {
      const map = page.locator('[data-demo="unmet-heatmap"]');
      await bring(page, map);
      const b = await map.boundingBox();
      if (b) { await glide(page, b.x + b.width * 0.25, b.y + b.height * 0.4, 24); await sleep(900); await glide(page, b.x + b.width * 0.7, b.y + b.height * 0.6, 28); await sleep(1500); }
    },
  },
  s4: {
    persona: 'A', secs: 8,
    prep: async ({ page }) => { await go(page, '/overview'); },
    run: async ({ page }) => {
      await bring(page, heading(page, 'Shifts at risk'), 2200);
      await bring(page, heading(page, 'Incentives'), 2400);
    },
  },

  // ---- Fill --------------------------------------------------------------
  s5: { // writes: posts a week of shifts for Cedar Ridge Health, from the forecast
    persona: 'F', secs: 10,
    prep: async ({ page }) => { await go(page, '/value'); },
    run: async ({ page }) => {
      const link = page.getByRole('link', { name: /from the forecast/ }).first();
      await bring(page, link, 700);
      await clickOn(page, link, { wait: 1200 });
      await settle(page);
      await sleep(1400);
      const box = page.getByRole('status', { name: 'Recommended incentive' });
      if (await box.isVisible().catch(() => false)) { await bring(page, box, 1800); await maybeClick(page, box.getByRole('button', { name: /apply|use/i })); }
      await sleep(900);
    },
  },
  s6: {
    persona: 'F', secs: 9,
    prep: async ({ page }) => { const shift = await nightShift('F'); await go(page, `/board/${shift.shiftId}`); },
    run: async ({ page }) => {
      await glide(page, 700, 300); await sleep(600);
      await bring(page, page.locator('[data-demo="escalation-timeline"]'), 2800);
      await smoothScroll(page, 200); await sleep(1500);
    },
  },
  s7: {
    persona: 'S', secs: 7,
    prep: async ({ page }) => {
      const shift = await nightShift('S');
      const nurses = (await apiGet('S', '/clinician')).filter((c) => c.discipline === 'RegisteredNurse');
      // A nurse who fails on a credential: the reason the screen is for.
      let pick = null, fewest = 99;
      for (const c of nurses.slice(0, 120)) {
        const r = await apiGet('S', `/eligibility/shift/${shift.shiftId}/clinician/${c.clinicianId}`);
        const text = (u) => `${u.requirement} ${u.message}`;
        const cert = r.unmet?.some((u) => /certif|ACLS|BLS/i.test(text(u)));
        // One clear credential reason, nothing odd beside it (no 800-mile distances, no raw enum names).
        if (cert && !r.unmet.some((u) => /miles|RegisteredNurse/.test(text(u))) && r.unmet.length < fewest) { pick = c; fewest = r.unmet.length; }
      }
      if (!pick) throw new Error('no nurse fails on a credential for the night shift');
      await go(page, `/eligibility?shift=${shift.shiftId}`);
      await page.getByLabel('Clinician').selectOption(pick.clinicianId);
      await settle(page, 600);
    },
    run: async ({ page }) => {
      await glide(page, 700, 320); await sleep(900);
      await smoothScroll(page, 200); await sleep(2800);
    },
  },
  s8: { // the offer arrives on the nurse's phone (the staff view of her phone)
    persona: 'S', secs: 10,
    prep: async ({ page }) => { await openPhone(page); },
    run: async ({ page }) => { await sleep(1000); await glide(page, 720, 380); await sleep(1600); await smoothScroll(page, 200); await sleep(2200); },
  },
  s9: { // writes: she replies YES and the shift is booked
    persona: 'S', secs: 6,
    prep: async ({ page }) => { await openPhone(page); },
    run: async ({ page }) => {
      const box = page.getByLabel('Text message');
      await clickOn(page, box, { wait: 400 });
      await box.pressSequentially('YES', { delay: 180 });
      await sleep(500);
      await clickOn(page, page.getByRole('button', { name: 'Send' }), { wait: 2600 });
    },
  },
  s10: { // the facility's board: the same shift, now filled
    persona: 'F', secs: 7,
    prep: async ({ page }) => { await go(page, '/board'); },
    run: async ({ page }) => {
      await glide(page, 700, 330); await sleep(700);
      await bring(page, page.getByRole('region', { name: /^Filled/ }), 1500);
      await glide(page, 600, 420); await sleep(1800);
    },
  },

  // ---- Shift day (clinician on a phone) ----------------------------------
  s11: {
    persona: 'C', phone: true, secs: 8,
    prep: async ({ page }) => { await go(page, '/shifts'); await page.evaluate(() => window.scrollTo(0, 0)); },
    run: async ({ page }) => {
      await glide(page, 195, 420); await sleep(700);
      await clickOn(page, page.getByRole('button', { name: /^Map$/ }), { wait: 1500 });
      await glide(page, 200, 380); await sleep(2400);
    },
  },
  s12: {
    persona: 'C', phone: true, secs: 8,
    prep: async ({ page }) => { await go(page, '/schedule'); },
    run: async ({ page }) => { await glide(page, 195, 400); await sleep(900); await smoothScroll(page, 340); await sleep(2800); },
  },
  s13: { // writes: check in at the unit
    persona: 'C', phone: true, secs: 8,
    prep: async ({ page }) => { await go(page, '/schedule'); },
    run: async ({ page }) => {
      await glide(page, 195, 400); await sleep(700);
      const btn = page.locator('[data-demo="check-in"]').first();
      await clickOn(page, btn, { wait: 1400 });
      await maybeClick(page, dialog(page).getByRole('button', { name: /anyway|check in/i }), { wait: 1600 });
      await sleep(1800);
    },
  },
  s14: { // writes: the facility signs off the hours
    persona: 'F', secs: 7,
    prep: async ({ page }) => { await go(page, '/sign-off'); },
    run: async ({ page }) => {
      await glide(page, 700, 330); await sleep(900);
      await clickOn(page, page.locator('[data-demo="approve-hours"]').first(), { wait: 2400 });
      await sleep(800);
    },
  },
  s15: { // writes: instant pay
    persona: 'C', phone: true, secs: 8,
    prep: async ({ page }) => { await go(page, '/earnings'); },
    run: async ({ page }) => {
      await glide(page, 195, 380); await sleep(800);
      await clickOn(page, page.locator('[data-demo="get-paid-now"]').first(), { wait: 1500 });
      await sleep(1200);
      await clickOn(page, dialog(page).getByRole('button', { name: /^Send/ }), { wait: 2400 });
    },
  },
  s16: { // writes: offer the night shift to a colleague
    persona: 'C', phone: true, secs: 6,
    prep: async ({ page }) => { await go(page, '/schedule'); },
    run: async ({ page }) => {
      await clickOn(page, page.locator('summary[aria-label^="Actions for"]').first(), { wait: 700 });
      await clickOn(page, page.getByRole('button', { name: 'Offer this shift' }).first(), { wait: 1500 });
      await clickOn(page, dialog(page).getByRole('button', { name: 'Offer the shift' }), { wait: 2400 });
    },
  },

  s17: { // writes: approve an uploaded credential, then the expiry radar
    persona: 'A', secs: 8,
    prep: async ({ page }) => { await go(page, '/credentials/review'); },
    run: async ({ page, rec }) => {
      await glide(page, 700, 330); await sleep(1200);
      await clickOn(page, page.getByRole('button', { name: 'Approve' }).first(), { wait: 2000 });
      await rec.hidden(() => go(page, '/credentials/expiring'));
      await glide(page, 700, 360); await sleep(2400);
    },
  },
  s18: {
    persona: 'F', secs: 7,
    prep: async ({ page }) => { await go(page, '/float-pool'); },
    run: async ({ page }) => { await glide(page, 700, 360); await sleep(900); await bring(page, heading(page, 'In the pool'), 2200); await bring(page, heading(page, 'Invite a clinician'), 1800); },
  },
  s19: {
    persona: 'F', secs: 10,
    prep: async ({ page }) => { await go(page, '/value'); },
    run: async ({ page }) => { await glide(page, 700, 330); await sleep(1600); await bring(page, heading(page, 'Spend against budget this month'), 3600); },
  },
  s20: {
    persona: 'F', secs: 8,
    prep: async ({ page }) => { await go(page, '/reports/business-review'); },
    run: async ({ page }) => { await glide(page, 700, 330); await sleep(1500); await smoothScroll(page, 300); await sleep(2800); },
  },
  s21: {
    persona: 'A', secs: 6,
    prep: async ({ page }) => { await go(page, '/audit'); },
    run: async ({ page }) => { await glide(page, 700, 330); await sleep(1200); await smoothScroll(page, 200); await sleep(2600); },
  },
  s22: {
    persona: 'A', secs: 7,
    prep: async ({ page }) => { await go(page, '/overview'); },
    run: async ({ page }) => { await bring(page, heading(page, 'Expected shortfall'), 4200); },
  },
  s23: {
    persona: 'A', secs: 8,
    prep: async ({ page }) => { await go(page, '/settings/messages'); },
    run: async ({ page, rec }) => {
      await glide(page, 700, 330); await sleep(2200);
      await rec.hidden(() => go(page, '/settings/escalation'));
      await glide(page, 700, 360); await sleep(2800);
    },
  },
};
