# Sidi Barrani

A web app for the Swiss card game Sidi Barrani: four seats at a table, each taken by a person or an AI. What a player
reads is German; code, comments and documents are English.

## Start here

Read in this order, then say briefly what you understood before proposing anything:

1. `docs/product.md`: what the app is and is not.
2. `docs/rules.md`: the game and its settings; the only place where rules are defined.
3. `docs/architecture.md`: the parts, what always holds, the decisions and their reasons.
4. `work/plan.md`: the steps, the open questions.
5. `git log -5`: why things are as they are.

Before touching the AI also `docs/ai.md`; before touching identity, hosting or anything that is reachable from outside `docs/security.md`.
All documents and who they are for: `README.md`.

## The mantra

**Simple, elegant, compact, powerful, converged.** One way to do a thing. Less text, less code, fewer parts.

## Two kinds of documents

- `docs/` says what **is**: present tense, no history. If the code changes it, it changes with the code.
- `work/` says what **changes**: steps, ideas, before → after, open questions. Finished things leave it.
- **Origin.** A rule names its source, a decision its reason and what was rejected, a picture its licence, a trained
  network its version, settings and results.

## Working together

- Within an agreed step, work on your own and decide the details.
- Ask before: a new concept, or a second way to do something that exists; a new dependency that ships with the app; a rule
  that `docs/rules.md` leaves open; anything that leaves this machine (push, publish, deploy).
- Before a step is called finished: the checks are green, and a fresh agent that does not know your reasoning has
  reviewed the change. For a small change `./check.sh` is enough here, because GitHub plays all games on every push to `develop`. A review reads and
  reasons, and does not repeat the checks: a quarter of an hour for a small change, longer where more could go wrong.
- `develop` is the main line. Work happens on `feature/<name>` and is squashed into `develop`; nothing is committed to
  `develop` directly. `archive/<year>-<name>` keeps earlier attempts and is never changed.
- Commit messages are short and in English, without attribution lines. There are no tickets.
- Other branches are checked out beside this one in `.worktrees/`. Run commands from the root of the repository: a shell call that begins
  with `cd` moves the whole session there.
- Keep answers short. Give the context needed to understand them, say what is and what would change, and put decisions
  and questions last.

## Commands

- `dotnet run --project src/SidiBarrani.AppHost`: server and app for development, app on http://localhost:4200
- `./check.sh`: the quality gate, C# and app side by side; in PowerShell `.\check`. One part: `./check.sh app`, or `csharp`. With Docker also `e2e`, whole
  games against the site as in operation, and `offline`, which builds the offline half into `artifacts/offline`, where the development
  server finds it, and plays it. `all` is everything. Every step is a line with its time, its output stands in `artifacts/checks/`
- `npm run e2e` in `app/`: the games on this working copy; it builds and starts the server by itself. One flow on one device:
  `npm run e2e -- --project iphone -g "last trick"`. Once before: `npx playwright install chromium webkit`
- `npm run types` in `app/` after a change of the API

Never edit by hand: `app/openapi.json`, `app/src/app/api/types/`.

## Guidelines

@docs/guidelines/communication.md
@docs/guidelines/backend-style.md
@docs/guidelines/backend-app.md
@docs/guidelines/angular-style.md
@docs/guidelines/angular-app.md

`communication.md` and the two `-style.md` are unchanged copies, shared with the maintainer's other projects: a change goes into all of them.
So are the skills `orient`, `polish`, `fresh-review` and `dependabot`. What holds only here is in the two `-app.md`.
