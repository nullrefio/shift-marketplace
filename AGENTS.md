# AGENTS.md

## What this is

**Nullref.ShiftMarketplace**: a per diem shift marketplace where facilities post single open
shifts and nearby, pre-credentialed nurses and therapists claim them. Proof of concept; not a live service.

## Start here

Read order when arriving cold: `C:\code\standards.md`, then
`C:\code\locumtenens\src\AGENTS.md` (the reference layout this repo copies), then
[`docs/decisions.md`](docs/decisions.md), then [`src/AGENTS.md`](src/AGENTS.md). If a decision and the standard disagree, **stop and ask**. Don't improvise.

## Layout

```
docs/            Decisions, what each integration needs, the simulated parts and the worker-model note.
src/             Everything that builds (the .NET solution and the Website npm project).
deploy/          Template deploy to any Linux server with Docker (see its README).
documentation/   `index.html` feature tour (no stack details) and `tech-docs/`.
```

## Repository home page

[`README.md`](README.md) is the GitHub home page; its images are in `docs/images/`. They are frames from the demo
recordings of 2026-10-28 (`demo/public/clips/`, except `hero.png`, the video poster), so retake them when the UI changes.
Checked 2026-12-26: local links resolve, and `shiftmarketplace.cc/demo` and `/video` work. The local setup steps in it
were written from the docs and have not been run.

## Known gaps / verification status

The implementation plans are complete and were removed on 2026-12-27 at the owner's request. Live integrations are blocked on systems that do not exist. The solution builds and its tests pass,
the migration and seed ran on PostgreSQL, and the website's `npm run verify` passes. The Playwright flow has not been run; see "Deploying" for `deploy/`. See
[`src/AGENTS.md`](src/AGENTS.md) for the detail and the open standards-audit items.

## Deploying

`deploy/` is the public template (`deploy.ps1`, self-contained compose with Caddy). The owner's live-site scripts are in
`deploy-private/`, which is git-ignored and exists only on the owner's computer. Do not copy server addresses, key names or
other projects' names from it into tracked files. Moved there 2026-12-26; no live deploy has been run since.

The owner asked for this on 2026-12-26: replace the real deploy files with a template that pushes the API, website and demo data
to any server.

**Template test, 2026-12-27** (local Docker on ports 8088/8443, test stack removed afterwards): `-Action package`, `server.sh`
`up`, `seed` and `reset`, demo sign-in and the admin overview all worked. `reset` replaced the database volume and kept the
certificate volume. **Not tested:** the `ssh`/`scp` upload to a real server, and HTTPS with a real domain.

**Build break fixed, 2026-12-27.** At `0ed353e` the `Nullref.*` 2026.1102.2005 upgrade had removed the in-memory `ToPaged`
(now an overload of `ToPagedModel`), so nothing built. After the one-line fix: solution builds, 704 .NET tests pass (the
PostgreSQL concurrency test on a temporary container), website `npm run verify` passes, and the template was packaged, started
and seeded from the fixed code, with demo sign-in and `shifts-for-me` returning 200.

**2026-12-27, at the owner's request**:

- Implementation plans removed (`PLAN.md`, `PLAN-phase-5.md`, the website redesign plan). Their numbered decisions are in
  `docs/decisions.md`; the UI rules and class catalogue are in the Website `AGENTS.md`.
- `Nullref.*` moved to `https://nuget.nullref.io/index.json` at 2026.1226.1927. That feed did not publish
  `Nullref.Analyzers.CommandQueryGenerator` or `Nullref.Geolocation.ApiGateway.ApiClient`, so those two still come from
  `C:\code\nullref-nuget`. **Open:** publish them, then drop the local source so others can build.
- Checked: restore from an empty cache, build, 704 .NET tests (with PostgreSQL), website `npm run verify`, and the template's
  migrations, seed, sign-in and `shifts-for-me` in local Docker.

**History squashed 2026-12-27** at the owner's request: `main` starts from one commit. Commit ids mentioned above (such as
`0ed353e`) are not in this history; the owner's computer keeps a bundle of the earlier one. Older clones must be re-cloned.

**2026-12-27, later:** the owner asked to update the `Nullref` libraries from the public feed. It now publishes all of them, so
the local folder source was removed from `nuget.config`: `Nullref.Common.*` and `EFCore.Extensions` 2026.1227.1929,
`CommandQueryGenerator` 2026.1227.2027, Geolocation `ApiClient` 2026.1227.2106 (needs `NodaTime` 3.3.7). The open item above is
closed. Checked: restore from an empty cache, build, 704 .NET tests, and migrations, seed, sign-in and `shifts-for-me` in Docker.
