# Sidi Barrani

The Swiss card game Sidi Barrani in the browser: four seats at a table, each taken by a person or an AI. Bid, take tricks, say Sidi. A private
project for a small circle; the app speaks German.

## Try it

You need [.NET 11](https://dotnet.microsoft.com/download) and Node 26.

```
dotnet run --project src/SidiBarrani.AppHost
```

Then open **http://localhost:4200**. The first start takes a minute longer, because it installs the packages of the app. The page that opens by
itself shows the logs of server and app.

That is the half of the app for playing with friends. The half for playing alone has its C# in the page and is built apart, once for a try and
again after a change (some minutes, needs Docker): `docker build --target alone --output artifacts/alone .` Without it `/app/` says so.

## Check it

`./check.sh` builds and tests everything, as GitHub does for every push. `./check.sh --e2e` also plays whole games against the site as it runs in
operation, with both halves of the app, and `./check.sh --alone` builds the half for playing alone and plays it where there is no server and no
internet; both need Docker, and once `npx playwright install chromium webkit` in `app/`.

## Read about it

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
