// Gemini TTS. node scripts/tts.mjs --ssml-only   (words/second table, no API)  |  node scripts/tts.mjs [Walkthrough]
// Google Cloud Text-to-Speech with a Gemini voice (as in C:\\code\\HireHub\\demo). Auth: GOOGLE_TTS_API_KEY, or a gcloud login.
import fs from 'node:fs'; import { execSync } from 'node:child_process'; import path from 'node:path'; import { fileURLToPath } from 'node:url';
const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const vo = JSON.parse(fs.readFileSync(path.join(root, 'voiceover.json'), 'utf8'));
const byId = Object.fromEntries(vo.scenes.map((s) => [s.id, s]));
const say = (t) => Object.entries(vo.aliases).reduce((a, [k, v]) => a.split(k).join(v), t);
const only = process.argv.includes('--ssml-only');
const cuts = process.argv.slice(2).filter((a) => !a.startsWith('--'));
const todo = cuts.length ? cuts : Object.keys(vo.cuts);
fs.mkdirSync(path.join(root, 'audio'), { recursive: true });
const marker = path.join(root, 'audio', '_FALLBACK_CHIRP3.txt');
const useKey = !!(process.env.GOOGLE_TTS_API_KEY || process.env.GEMINI_API_KEY);
// Fallback (API-key) files are placeholders: a gcloud run wipes them and writes the real Gemini voice.
if (!useKey && !only && fs.existsSync(marker)) { for (const f of fs.readdirSync(path.join(root, 'audio'))) if (f.endsWith('.wav') || f === '_FALLBACK_CHIRP3.txt') fs.rmSync(path.join(root, 'audio', f)); }
if (useKey && !only) fs.writeFileSync(marker, 'These WAVs use the Chirp 3 HD fallback voice (API key). Run node scripts/tts.mjs with gcloud logged in (no key env var) to replace them with the Gemini voice.\n');
let bad = 0;
for (const c of todo) {
  const cut = vo.cuts[c];
  for (const id of cut.scenes) {
    const s = byId[id]; const text = s[cut.key] || s.line; const words = text.split(/\s+/).length;
    const wps = words / Math.max(s.secs * (cut.scale || 1), words / 2.2 + 0.3);
    const flag = wps > 2.4 ? 'TOO FAST' : '';
    if (flag) bad++;
    console.log(`${c}\t${id}\t${words}w\t${wps.toFixed(2)} w/s\t${flag}`);
    if (only) continue;
    const out = path.join(root, 'audio', `${c}-${id}.wav`); if (fs.existsSync(out)) continue;
    const key = process.env.GOOGLE_TTS_API_KEY || process.env.GEMINI_API_KEY;
    // Gemini TTS model needs a gcloud login on the voice project; a plain API key can only use the Chirp 3 HD voice of the same name.
    const gemini = !key || process.env.TTS_MODEL === 'gemini';
    let auth = {};
    if (!key) auth = { Authorization: 'Bearer ' + execSync('gcloud auth print-access-token', { encoding: 'utf8' }).trim() };
    const r = await fetch('https://texttospeech.googleapis.com/v1/text:synthesize' + (key ? `?key=${key}` : ''), {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', ...auth, ...(!key && vo.project ? { 'X-Goog-User-Project': vo.project } : {}) },
      body: JSON.stringify({ input: gemini ? { text: say(text), prompt: vo.stylePrompt } : { text: say(text) }, voice: gemini ? { languageCode: 'en-US', name: vo.voice, modelName: vo.model } : { languageCode: 'en-US', name: 'en-US-Chirp3-HD-' + vo.voice }, audioConfig: { audioEncoding: 'LINEAR16', sampleRateHertz: 24000 } }) });
    if (!r.ok) throw new Error(`TTS ${c}/${id}: ${r.status} ${(await r.text()).slice(0, 300)}`);
    fs.writeFileSync(out, Buffer.from((await r.json()).audioContent, 'base64'));
  }
}
if (bad) console.log(`\n${bad} line(s) flagged: shorten them.`);
