# Plan

What we change: the next steps, the open questions, ideas. What is true once built stands in `docs/`; what is finished leaves this file
and stays in `git log`.

## First: an app to show (goal of the maintainer: his uncle installs it)

The page was published for the first time with its button on 1 January 2027. Left:

1. **Try one Android phone and one iPhone.**
2. **The steps for installing on the public page** made no sense to the maintainer. They have to get simpler. Edge shows its popup only where the
   app is not installed yet, and the page does not say so; what Firefox can do and what not has to be plain as well.
3. **Updates are too quiet for a device with the very first version:** it fetches the new one without a word during one start and only shows it with
   the next. Played through against the real page. From the present version on the start page says "Neue Version bereit".

Left from the reviews, all branches are merged: the last fixes of the solo version were tested but not reviewed by a fresh agent; one library and
one list of commands for both builds (below, "One app"); scripts smuggled in through a name were only looked for in the code, not tried in
the finished app; the base images were not checked for known holes; on a small phone on its side (up to about 670 px wide) the stamp of a Sidi lies
over the end of the sentence beside it in the head of the table.

The long training starts on 1 January at 22:00 (`artifacts/training/tonight.sh`), results in `artifacts/training/night-results.txt`. `joint4` goes into the
app only if it does better with the stranger `apart3` and is no weaker in the `duel`. `joint3` was not better in the duel (+0.5 ± 1.8) and stayed out.

## Next, in this order

1. **One app,** see below: alone on the device, with friends on the server, one build, one address.
2. **A server for friends,** see below.
3. **The AI plays well with people,** see below.

Later, an idea of the maintainer: **a counting aid** ("Zählhilfe"), a switch of the table beside the rules, off by default, because counting along is
part of the game and it would be unfair if only some had it. In the head of the table, below the score, the card points of the running round
(+43, +12), below the bid how many trumps are gone (5 of 9). A mark shows when the bid is already reached, or can no longer be. The AI knows both anyway.

Also later: look back at a finished round with open hands; the score sheet at the side on tablet and computer; spoken bids; how rounds
are summed and rounded; when a team may declare victory; Weisen and Stöck (extra points only); login; team names; a successor for
`openapi-typescript`, which gets no more updates.

`artifacts/` is outside git: `site/` is what stands on GitHub Pages, `site-next/` what comes next, `first-version/` the app that was published
first, for a test, `training/` has networks and logs, `rounds/` the finished rounds of the development server, `reviews/` the trial code of the
two architecture reviews.

## One app

Two independent reviews came to the same picture. One address hands out everything. Whoever opens it once can install it, on Android, iPhone,
Windows and Mac. Alone one plays on the device, always, also with internet; with friends on the server the app came from. So the address of the
server stands nowhere in the code.

```
Game ◄ Players ◄ Rooms ◄─ Server   HTTP, cookie, files, limits
                       ◄─ Offline  bridge to the page, for one person
```

- **A library `SidiBarrani.Rooms`:** rooms, screens, kept tables, without ASP.NET. Today the offline project compiles the server's files by link,
  and the tests those of the offline project.
- **One list of commands** (`RoomCommand`, closed, so the compiler knows all), one address `POST /api/rooms/{code}/commands`, and the page
  passes on the same JSON. Today `RoomEndpoints` and `PageServer` list the same ones twice, and only a test notices a forgotten one. It then
  does not compile.
- **The app picks the way by the table:** the one on the device has the fixed code `ALLEIN`, which the server never gives out. "Play alone"
  on the server goes, and the start page needs no `canShare` any more. The C# in the page starts only when a table on the device is opened.
- `main.offline.ts`, `index.offline.html`, the second configuration and `Dockerfile.offline` go into the normal ones. The service worker
  answers for the app's own files only, never for `/api`. The page policy in `AppFiles` then needs `script-src 'self' 'wasm-unsafe-eval'`, for
  the C# in the page.
- **Whoever has installed the app from GitHub Pages** keeps it, and their game: what must stay for that is in `docs/architecture.md`, "Alone on
  the device".
- **Guards:** a kept table comes back as everybody saw it, today only as its one person did; the end-to-end games for one person also run on
  the device.

Trial code: `artifacts/reviews/one-app.patch`, `RoomCommand.cs`, `rooms-library/`.

**Not now:** a program for the app stores. iPhone: a Mac, 99 USD a year, or reinstalling every 7 days. Android: registration with Google, and
every update is a new file. And a program's pages come from another origin than the server, which breaks cookie, stream and links. The same files
can still be wrapped later, if the iPhone loses games, if invitations have to open the app, or if the phone is too slow for the AI.

## A server for friends

One process keeps all tables in memory, behind Caddy: how that runs is in `docs/architecture.md` and `deploy/README.md`, what stops whom in
`docs/security.md`. Left:

1. **Tables that survive a restart: only if it costs next to nothing.** The maintainer accepts that a restart or an update ends the running
   games. The library needs a kept table for the device anyway; if a file per table is then a few lines more, they come along, otherwise not.
   Trial code: `artifacts/reviews/server.diff`.
2. **Once for real:** publish an image, a server, a name. What to settle before is in `docs/security.md`.

A login later brings the same seat on a second device and results over the years, no protection against cheating: everybody only gets their own
cards anyway. It would plug in at `Person` alone; nothing has to be prepared.

Found on the way: an AppHost that was not stopped with Ctrl+C can stay behind and block the ports of the next start.

## The AI plays well with people

The maintainer's round has no signs, except that a raise by 20 can mean "I have the Puur". But the AI has found a language of its own (30,000
deals at first sight): it opens with 70 or more only with the Puur (95 to 100 %), with 40 hardly ever (12 %); raising a partner's 40 or 60 says
"I have it" (80 to 87 %); and its most frequent opening, "40 Undenufe", is often only a waiting bid. A person as partner is misread and misreads.

An AI is told who is a stranger, and can practise with somebody who bids by feeling (`plain`), but the networks in the app have not done so yet:

1. **The long training with strangers** is prepared and waits for the maintainer's word: `artifacts/training/night.sh`, about 14 hours on the
   graphics card. Three AIs learn apart from each other, then ours practises with `plain` and two of them. Nobody practises with the third: it
   shows how well ours plays with somebody it has never met. An empty file `pause` beside it makes it rest.
2. **Into the app** if it beats the networks there, above all with a stranger as partner.
3. **More practice,** as long as it brings something, and a wider card network once it no longer does.

Looked at after a game of the maintainer: after the Puur the AI leads trump again in about half of the cases, and by its own reckoning that is
right (1,122 cases). Its Sidis come in 42 % of the rounds and are right in 73 %; they pay from about half.

Tried and left out: a network twice as wide (half as fast, far behind after the same time), and guesses chosen by how well they explain the bids
of the others (nothing measurable).

## Open with the maintainer

- **On the first two phones,** Android and iPhone: how long does the first start take, and the next one? Is the game still there after a locked
  phone, and after a day? Does a touch answer at once while an AI thinks? Is everything still in reach with the large text that many older
  people set on Android? It makes the page as narrow as 280 px, and nobody has looked at that yet.
- **The old card pictures** are out of the history of every branch. GitHub keeps old commits for a while for whoever knows their number; only its
  support or a repository created anew removes them for good. Is that needed?
- **For the server:** whose account, which address? The address should be final before friends install the app: another one is another app,
  and name and game stay behind.
- **Sidi among people:** whoever is faster wins. To be tried with two people.
- **The AI on a slow phone:** it thinks only as long as its pause, so "schnell" may make it weaker there. To be tried on real phones.
