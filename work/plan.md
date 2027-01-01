# Plan

What we change: the next steps, the open questions, ideas. What is true once built stands in `docs/`; what is finished leaves this file
and stays in `git log`.

## Where the work is (2027-01-01)

Each branch is checked out in `.worktrees/`. They go into `develop` in this order; those that wait are rebased onto it each time.

| Branch | What | State |
| --- | --- | --- |
| `feature/ways-in` | start page, table page, seats, people who come and go, end of a game | being built |
| `feature/offline` | the solo version inside the page, its faults found in review | being fixed |
| `feature/site` | the public page that installs the app, for GitHub Pages | being built |
| `feature/training` | the AI sees the lowest bid, steadier learning, a pause; gets the networks of the training | training runs |
| `feature/plain-person` | a practice partner who bids by feeling | being built |

`artifacts/` is outside git: `training/` keeps networks and logs, `rounds/` the finished rounds of the development server, `reviews/` the
trial code of the two architecture reviews. The older branches (`ai`, `ai-review`, `cards`, `findings`, `reviews`, `restart`) are contained in
`develop` and can go.

## Next, in this order

1. **The ways into a game** and **the public page** as a trial of the solo version: both are being built, see the table.
2. **One app,** see below: alone on the device, with friends on the server, one build, one address.
3. **A server for friends,** see below.
4. **Settings in their places,** with a preview of the card decks, see below.
5. **The AI plays well with people,** see below.

Later: look back at a finished round with open hands; the score sheet at the side on tablet and computer; spoken bids; how rounds
are summed and rounded; when a team may declare victory; Weisen and Stöck (extra points only); login; team names; a successor for
`openapi-typescript`, which gets no more updates.

## One app

Two independent reviews came to the same picture. One address hands out everything. Whoever opens it once can install it, on Android, iPhone,
Windows and Mac. Alone one plays on the device, always, also with internet; with friends on the server the app came from. So the address of the
server stands nowhere in the code.

```
Game ◄ Players ◄ Rooms ◄─ Server   HTTP, cookie, files, limits
                       ◄─ Offline  bridge to the page, for one person
```

- **A library `SidiBarrani.Rooms`:** rooms, screens, kept tables, without ASP.NET. Today the offline project compiles the server's files by link.
- **One list of commands** (`RoomCommand`, closed, so the compiler knows all), one address `POST /api/rooms/{code}/commands`, and the page
  passes on the same JSON. Today `RoomEndpoints` and `PageServer` list them twice and already differ. A forgotten command then does not compile.
- **The app picks the way by the table:** the one on the device has the fixed code `ALLEIN`, which the server never gives out. "Play alone"
  on the server goes. The C# in the page starts only when a table on the device is opened.
- `main.offline.ts`, `index.offline.html`, the second configuration and `Dockerfile.offline` go into the normal ones. The service worker
  answers for the app's own files only, never for `/api`.
- **Guards:** a kept table comes back as everybody saw it; the end-to-end games for one person also run on the device.

Trial code: `artifacts/reviews/one-app.patch`, `RoomCommand.cs`, `rooms-library/`.

**Not now:** a program for the app stores. iPhone: a Mac, 99 USD a year, or reinstalling every 7 days. Android: registration with Google, and
every update is a new file. And a program's pages come from another origin than the server, which breaks cookie, stream and links. The same files
can still be wrapped later, if the iPhone loses games, if invitations have to open the app, or if the phone is too slow for the AI.

## A server for friends

One process keeps all tables in memory; that is right for this, and several would only be needed for thousands of tables. One container as
today, behind **Caddy,** a small web server that gets its HTTPS certificate by itself: three lines where nginx needs 36.

1. **One limit for all AIs that think,** half of the processors together. Today each table takes that much for itself, and with 30 tables on two
   processors a command waits up to 4 seconds (tried; 0.07 with the limit). Under load only the AIs get weaker.
2. **Tables that survive a restart: only if it costs next to nothing.** The maintainer accepts that a restart or an update ends the running
   games. The library needs a kept table for the device anyway; if a file per table is then a few lines more, they come along, otherwise not.
3. **Page policy** (what a page may load) and HSTS in `AppFiles.cs`; needs `inlineCritical: false` in `angular.json`, and `'wasm-unsafe-eval'` for
   the tables in the page.
4. **Limits:** 200 tables, requests up to 16 KB, logs of limited size. New tables are not shown to strangers.
5. **`deploy/compose.yaml` and `deploy/Caddyfile`;** `check.sh --e2e` plays through them, so the tests see cookie, streams and policy as in
   operation. `ASPNETCORE_FORWARDEDHEADERS_ENABLED` is all our server needs to know that HTTPS ends in front of it.
6. **`docs/security.md`** with the accepted risks, the skill `security-audit`, and the workflow that publishes the image, as in
   angewandte-musiklehre. First risk: whoever knows the address can open tables; if that is abused, a password for opening, not for joining.

Trial code: `artifacts/reviews/server.diff`. A login later brings the same seat on a second device and results over the years, no protection
against cheating: everybody only gets their own cards anyway. It would plug in at `Person` alone; nothing has to be prepared.

Found on the way: when a table is gone, "Verbindung wird wiederhergestellt …" stays on the page; an AppHost that was not stopped with Ctrl+C can
stay behind and block the ports of the next start.

## Settings in their places

After a separate review. Three places, one question each: **Einstellungen** (what is mine: name, sounds, cards), the **table page** (what do we
play: rules, strength), the **menu in the game** (what can still change). A new table starts as one has last set one up, so there is no page for
defaults. Everything that is mine stays in the browser of this device; nothing follows to another one.

1. **The app writes its corner on every deck** (B D K A, as in the texts), so readability is no longer a question of the deck; `needsCorners` goes.
2. **A sheet instead of the dropdown:** every deck shows ♠10 ♦K ♣D ♥B as they overlap in a hand, and the own hand below changes at once. With
   one deck only there is no choice to show. "Bellot" becomes "Pokerkarten". Pictures: `artifacts/reviews/settings/`.
3. **"Einstellungen"** folds out at the bottom of the start page; the menu in the game has the headings "Für alle am Tisch" and "Nur für dich".
4. **"Eigene"** as a third button beside the two presets, naming what differs; today "Hausregeln" wipes one's own rules.

**The Swiss deck** (`decks/swiss-hasle.local`, hand-over in `work/card-deck.local.md`) is part of this step, because it changes words and symbols:

- `deck.json` says which suits a deck has (`"suits": "French"` or `"Swiss"`), and the server passes it on. Everything else follows from the deck one
  has chosen, in the app alone: whoever plays with Swiss cards reads "Rosen" where their partner reads "Herz". The server keeps sending codes.
- `texts.ts` holds the names once for each kind of suits: Rosen, Schilten, Schellen, Eicheln for hearts, spades, diamonds, clubs; Under, Ober,
  König, Banner for jack, queen, king, ten; corners U O K A. Sentences keep their placeholders (`{bid}`, `{card}`) and never name a suit.
- One place in the app gives the names and symbols of the chosen deck; whatever shows or speaks a suit asks there: bid, trump, buttons, corners,
  announcements, what a screen reader says. Four small symbols are to be drawn. Changing the deck in the middle of a game changes all of it at once.
- The pictures go in like the French ones: smaller, sources in `art/swiss-hasle`, credits beside the others. Licence: CC BY-NC-SA 4.0, so
  never for anything that earns money.

**Strength:** three levels, for all AIs at once or for each seat ("Verschieden"): a strong partner can sit with somebody who still learns. A level in between would change about 7 of 100 games, and nobody would notice. To check on real phones: an
AI thinks only as long as its pause, so on a slow one "schnell" may make it weaker.

## The AI plays well with people

The maintainer's round has no signs, except that a raise by 20 can mean "I have the Puur". But the AI has found a language of its own (30,000
deals at first sight): it opens with 70 or more only with the Puur (95 to 100 %), with 40 hardly ever (12 %); raising a partner's 40 or 60 says
"I have it" (80 to 87 %); and its most frequent opening, "40 Undenufe", is often only a waiting bid. A person as partner is misread and misreads.

1. **Practice with partners who bid by feeling** (`plain`), beside earlier AIs. To be measured with such a partner at the table.
2. **More practice,** as long as it brings something: watch `compare` and `duel`.
3. **A wider card network** once more practice no longer helps.

Looked at after a game of the maintainer: after the Puur the AI leads trump again in about half of the cases, and by its own reckoning that is
right (1,122 cases). Its Sidis come in 42 % of the rounds and are right in 73 %; they pay from about half.

Tried and left out: a network twice as wide (half as fast, far behind after the same time), and guesses chosen by how well they explain the bids
of the others (nothing measurable).

## Open with the maintainer

- **The old card pictures leave the history,** in all branches, also those of 2018 and 2019 with two backgrounds of unknown origin: once the
  branches above are in `develop`, in one go. Their fingerprints are in `artifacts/old-picture-ids.txt`, a copy of the pictures is with the
  maintainer. Then a push of every branch, which needs a word from the maintainer; and GitHub keeps old commits for a while.
- **For the server:** whose account, which address? The address should be final before friends install the app: another one is another app,
  and name and game stay behind.
- **Sidi among people:** whoever is faster wins. To be tried with two people.
