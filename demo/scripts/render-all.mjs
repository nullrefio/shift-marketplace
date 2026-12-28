// node scripts/render-all.mjs [Cut ...]  -> prepare, render each cut, poster. Voiced files get "-voiced" when WAVs exist.
import fs from 'node:fs'; import path from 'node:path'; import { spawnSync } from 'node:child_process'; import { fileURLToPath } from 'node:url';
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const run = (a) => { const r = spawnSync(a[0], a.slice(1), { cwd: root, stdio: 'inherit', shell: process.platform === 'win32' }); if (r.error) { console.error(r.error.message); process.exit(1); } if (r.status) process.exit(r.status); };
run(['node', 'scripts/prepare.mjs']);
const props = JSON.parse(fs.readFileSync(path.join(root, 'remotion/props.json'), 'utf8'));
const cuts = process.argv.slice(2).length ? process.argv.slice(2) : Object.keys(props);
for (const c of cuts) {
  const voiced = props[c].scenes.some((s) => s.audio);
  const out = `out/shiftmarketplace-demo-${c.toLowerCase()}${voiced ? '-voiced' : '-silent'}.mp4`;
  run(['npx', 'remotion', 'render', 'remotion/index.ts', c, out, '--crf=18', '--concurrency=2']);
}
run(['npx', 'remotion', 'still', 'remotion/index.ts', 'Walkthrough', 'out/shiftmarketplace-demo-poster.png', '--frame=' + (props.Walkthrough.scenes[0].frames - 5)]);
