# CLAUDE.md

**Instructions for this directory live in [`AGENTS.md`](AGENTS.md), not here.**

This repo stores all agent instructions in `AGENTS.md` files. This file is a pointer for
tools that look for `CLAUDE.md` first - do not put instructions in it, or they will drift
out of step with the `AGENTS.md` that everything else reads.

Read, in this order:

1. [`../AGENTS.md`](../AGENTS.md) - the platform-wide rules
2. [`AGENTS.md`](AGENTS.md) - this project's rules

After making changes, update `AGENTS.md` (here and the master `src/AGENTS.md`) with anything
learned. That rule lives in `src/AGENTS.md` and applies to all work in this repo.
