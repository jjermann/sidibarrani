# Sidi Barrani

[![CI](https://github.com/jjermann/sidibarrani/actions/workflows/ci.yml/badge.svg)](https://github.com/jjermann/sidibarrani/actions/workflows/ci.yml)

The Swiss card game Sidi Barrani in the browser, on phone and computer: four seats at a table, each taken by a person or an AI. Bid, take
tricks, say Sidi.

**[Play it](https://jjermann.github.io/sidibarrani/)** against three AIs: nothing to install, no account, and after the first visit also without
internet. The app speaks German.

<p>
  <img src="site/pictures/app-bidding.webp" width="260" alt="The bidding: four players at the table, and the own nine cards">
  <img src="site/pictures/app-trick.webp" width="260" alt="A trick in the middle of the table">
</p>

- **Alone or with friends.** Alone everything runs on your own device. With friends somebody opens a table on a server and sends a link; on free
  seats AIs play.
- **AIs that have learned it by themselves.** They were given the rules and nothing else, and played many million rounds against each other. They
  see only what a person in their seat would see.
- **Your rules.** House rules or published ones, and every setting can be changed.

A private project for a small circle. There is no public server for games with friends yet.

## Run it

You need [.NET 11](https://dotnet.microsoft.com/download) and Node 26.

```
dotnet run --project src/SidiBarrani.AppHost
```

Then open **http://localhost:4200**. The first start takes a minute longer, because it installs the packages of the app. The page that opens by
itself shows the logs of server and app.

That is the online half, for playing with friends. The offline half has its C# in the page and takes some minutes to build, once for a
try and again after a change: `./check.sh offline` (needs Docker). Until then `/app/` says so.

## Check it

`./check.sh` builds and tests everything, in PowerShell `.\check`; GitHub does the same for every pull request and every push to `develop`. `./check.sh all` also plays whole games, on
a computer, an Android phone and an iPhone (needs Docker, and once `npx playwright install chromium webkit` in `app/`).

## What is where

| | |
| --- | --- |
| `src/` | The C#: `Game` the rules, `Players` the AIs, `Rooms` the tables and the people at them, `Server`, `Offline` the same tables inside the page, `Training`, and `AppHost` for development |
| `app/` | The app, in Angular |
| `tests/` | The tests of the C#; those of the app lie beside its code, whole games in `app/e2e/` |
| `decks/`, `art/` | The cards as they are shown, and what they are made from |
| `deploy/`, `site/` | The way onto a server, and the public page |

| Document | Answers |
| --- | --- |
| [docs/product.md](docs/product.md) | What is the app, and what not? |
| [docs/rules.md](docs/rules.md) | How is the game played, what can be set, where do the rules come from? |
| [docs/architecture.md](docs/architecture.md) | How is it built, what happens when somebody plays a card, and why like that? |
| [docs/ai.md](docs/ai.md) | How does an AI think, how has it learned, how does one train it? |
| [docs/security.md](docs/security.md) | Who is trusted with what, and which risks are accepted? |
| [deploy/README.md](deploy/README.md) | How does it get onto a server? |
| [docs/glossary.md](docs/glossary.md) | Which word means what, in the app and in the code? |
| [docs/dependencies.md](docs/dependencies.md) | How are packages kept up to date? |
| [docs/guidelines/](docs/guidelines/) | How is the code written? |
| [work/plan.md](work/plan.md) | What comes next, and what is still open? |

The documents are for everybody. Only [CLAUDE.md](CLAUDE.md) and the skills in `.claude/` are instructions for the AI that helps to build this.

## Pictures and licences

The app names the same under "Über" on its start page.

- **Französische Jasskarten** (`decks/french-jass`): made for this app after the [French-Swiss pattern](https://i-p-c-s.org/pattern/ps-60.html) of
  the 19th century. Jacks, queens and kings were redrawn with an image AI from old black and white figures and coloured like the printed cards;
  symbols, numbers, aces and back are drawn by code, in the layout of those cards.
- **Pokerkarten** (`decks/french-bellot`): [SVG-cards](https://github.com/htdebeer/SVG-cards) by David Bellot, LGPL 2.1, converted to WebP.
- **Deutschschweizer Karten** (`decks/swiss-hasle`): after a deck from Hasle bei Burgdorf, late 19th century. Photos: © The Trustees of the British
  Museum ([1896,0501.805](https://www.britishmuseum.org/collection/object/P_1896-0501-805)), CC BY-NC-SA 4.0; worked on for this app, the figures
  redrawn with the help of an image AI. These pictures are under [the same licence](https://creativecommons.org/licenses/by-nc-sa/4.0/), so they must
  never be used for anything that earns money.
