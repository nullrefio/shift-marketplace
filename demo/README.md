# Shift Marketplace demo video

Scripted pipeline (ported from `C:\code\HireHub\demo`): Playwright drives https://shiftmarketplace.cc, a CDP screencast
records the page (cursor and click ripple are drawn in the page), Remotion composes the cuts with captions, section chips,
brand cards and a phone frame for the clinician scenes, Gemini TTS voices them.

```
npm i
node capture/run.mjs [s2 s8 ...]          # capture scenes (all if none) -> capture/out/<id>.mp4 ; needs Chromium (CHROME_PATH)
node scripts/tts.mjs --ssml-only          # words per second table
GEMINI_API_KEY=... node scripts/tts.mjs   # synthesize audio/<Cut>-<id>.wav
node scripts/render-all.mjs               # prepare + render every cut + poster + .srt  -> out/
```

Cut: `Walkthrough` only (about 3:30). Edit narration in `voiceover.json`
and scene actions in `capture/scenes.mjs`; `scenes.json` holds the base URL, viewports, personas and the on-screen guard list.

Before capturing: re-seed the site (`deploy/deploy.ps1 -Action reset`), because the seed is relative to the moment it runs (the nurse's booked shift
starts 20 minutes after it). Personas sign in through the site's `/demo` page (`capture/.auth`, git-ignored); the password is
never typed. Every take loads pages with `?freeze=1`, so polling and animations hold still. `guard()` fails a take if the page
shows `simulated`, `stub`, `mock`, `TODO`, `coming soon`, `not configured`, `localhost` or the demo password.
Scenes that write data (post, reply YES, check in, sign off, instant pay, swap, approve) run last and in story order; re-seed
before retrying a failed take of one of them and again after the final capture.
