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

## Check it

`./check.sh` builds and tests everything, as GitHub does for every push. `./check.sh --e2e` also plays whole games against the site as it runs in
operation; that needs Docker, and once `npx playwright install chromium webkit` in `app/`.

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

- **Französische Jasskarten** (`decks/french-jass`): made for this app after the French-Swiss pattern of the 19th century, the figures with the help
  of an image AI.
- **Französische Karten (Bellot)** (`decks/french-bellot`): [SVG-cards](https://github.com/htdebeer/SVG-cards) by David Bellot, LGPL 2.1, converted
  to WebP.
