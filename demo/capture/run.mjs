// usage: node capture/run.mjs s2 s6 ...   (no args = all scenes in order)
import fs from 'node:fs';
import path from 'node:path';
import { launch, personaContext, newContext, Rec, root, guard, until } from './lib.mjs';
import { scenes, WRITES } from './scenes.mjs';

const want = process.argv.slice(2);
// No arguments: the scenes that only read first, then the ones that write data, in story order.
const ids = want.length ? want : [...Object.keys(scenes).filter((x) => !WRITES.includes(x)), ...WRITES];
const browser = await launch();
const results = {};
for (const id of ids) {
  const sc = scenes[id];
  if (!sc) { console.log('unknown scene', id); continue; }
  const ctx = sc.persona ? await personaContext(browser, sc.persona) : await newContext(browser);
  const page = await ctx.newPage();
  const rec = new Rec(page, id, { phone: !!sc.phone });
  try {
    await sc.prep?.({ page, ctx });          // runs before recording starts (load pages, no frames)
    await rec.start();
    await page.mouse.move(700, 420);          // forces a first frame
    await sc.run({ page, ctx, rec });
    await guard(page);
    await until(rec, sc.secs);
    const r = await rec.stop();
    results[id] = r.seconds;
    fs.writeFileSync(path.join(root, 'capture/out', id + '.json'), JSON.stringify({ id, seconds: r.seconds, target: sc.secs }));
    console.log('OK  ', id, r.seconds + 's', '(target', sc.secs + 's)');
  } catch (e) {
    console.log('FAIL', id, String(e.message || e).split('\n')[0]);
    await page.screenshot({ path: path.join(root, 'capture/out', id + '.fail.png') }).catch(() => {});
    process.exitCode = 1;
  } finally {
    await ctx.close();
  }
}
await browser.close();
