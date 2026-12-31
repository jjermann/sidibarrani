# Architecture

How the app is built and why (the ADD). What it is: `product.md`. The game: `rules.md`. The words: `glossary.md`.

> Numbers marked *measured* come from throwaway prototypes on the maintainer's laptop, 2026-12-31.

## The parts

```
   app (Angular)  ── commands ──►  Server ──uses──►  Players        Training
   what one sees  ◄── views ─────  rooms, people,    AI players     AIs play and learn
                                   time, network        │               │
                                       └────────► Game ◄┴───────────────┘
                                     rules, rounds, rooms, views: pure
```

| Part | Knows | Does not know |
| --- | --- | --- |
| `Game` (C# library) | rules and settings, a round, a game, a room with its seats, what each seat may see | who plays, time, network, chance: dealt cards come from outside |
| `Players` (C# library) | how an AI answers a question, from the view of its seat only | rooms, time, network, other players' cards |
| `Server` (ASP.NET Core) | rooms in use, people and their connections, everything that takes time | any rule of the game |
| `app` (Angular) | how a view looks and which command a touch means | any rule of the game |
| `Training` (C#, TorchSharp) | how a network learns from many games | rooms, server |

`AppHost` (Aspire) starts server and app together for development.

## One question at a time

A round is a sequence of single questions. The state always names exactly one seat that is asked and what it may answer;
the answer leads to the next state. There is no "at the same time" and no clock in the game, so the same course of play
works for people, for AIs and for training:

```
while (!round.IsOver) round = round.Answer(round.Asked, player[round.Asked].Decide(round.ViewOf(round.Asked)))
```

**Sidi out of turn** fits in as a question of its own. After a bid, the opponents get their chance in a fixed order:

1. The next player speaks as usual: bid, pass or Sidi.
2. If they passed, the other opponent is asked "Sidi or nothing", before the bidder's partner may outbid.
3. The bidder's partner speaks, then the other opponent as usual, again with Sidi.

After a Sidi, the bidder and then the partner are asked "Barrani or nothing". A person may also call out a Sidi or Barrani
without being asked, as long as the settings allow it (`AllowedEarly`); an AI only answers when asked. "Nothing" is not
shown to the others.

## Answers are numbered once

Every possible answer has a fixed number, the same for all settings: 36 cards, pass, nothing, Sidi, Barrani and every bid
from 40 to 155 in steps of 5, 157, Match and General for six game types, in blocks with gaps for later additions. Settings
only decide which numbers are allowed at the moment. A network therefore always has the same outputs, and the log is a list of small numbers.

## Everyone gets every change, and only their own view

After every change, each seat gets a new, complete **view**: its own cards, everything public of this round (bids, tricks),
the score, the settings, who is asked, its own allowed answers, and what it could bid if it were asked. The view is built in
one place, `Game`, and it is the only thing that leaves the game: for the browser, the search AI and the network alike. What
is not in it cannot be sent, seen or used: other hands, "nothing" answers, times.

A view is a whole picture, not a difference. Reconnecting, a slow phone or a skipped message need no special case: the
newest view is always enough.

An AI sees the present round completely and the score, not the cards of earlier rounds: they are dealt anew every time.

**The app stays simple.** From the view the server makes a `RoomScreen`: everything seen from one's own seat and already
decided (is it my turn, who is missing, which cards may be played, every step of the result), each possible action with the
number that triggers it. The app draws and sends numbers back. What has just happened (a card, a call, a Sidi) it reads from
two screens in a row: so it can show a movement, a sound or an announcement, and none of it to somebody who only opens the
page.

**Between browser and server** this takes two plain web techniques, described in one OpenAPI document from which the types
of the app are generated:

- **Commands** are HTTP requests: open a room, take a seat, change a setting, answer. They return nothing but success or
  the reason for a refusal.
- **Views** come over one open stream per person (server-sent events). The browser reconnects by itself.

Every answer names the **moment** it was meant for (a number that changes with every bid and card). If someone calls Sidi
while a higher bid arrives, the server refuses it instead of applying it to the wrong bid.

*Rejected:* SignalR. It offers both directions in one connection, which is not needed here, and brings its own library and
messages that OpenAPI does not describe.

## Settings in one place

`RuleSet` holds every setting, with the presets as ready-made values and a check for combinations that make no sense. The
game asks the setting where the difference arises, each in one place. The app shows the common ones and hides the rest
behind "more"; which ones is a matter of the app. A new setting is one property, one place in the game, one line in the app.

**AI and settings.** The search AI works with every setting without training. A network gets the settings as part of its
input and is trained with changing settings, so one network serves many tables. For settings it has never seen, the search
AI plays.

## A room

A room is pure as well: seats, settings, pace, who is ready, the running game. A seat is held by a person or an AI, or is
empty. The server keeps the rooms in use, puts one change after the other and sends the views. The log of a game (settings,
dealt cards, answers) is enough to repeat it.

**A full trick lies on the table until somebody puts it away.** There is one table: whoever does it does it for all, and
the last trick can be looked at again at any time. A person who leads the next trick clears the table with that; an AI waits.

**What happens by itself**, and when, is decided in one place, `RoomHost`:

| What | After |
| --- | --- |
| an AI answers | a short, always equal pause: its pace tells nothing |
| silence after "Sidi or nothing" counts as "nothing" | some seconds; the person who is asked sees how many are left |
| a full trick goes | some seconds, unless the table clears by hand |

Somebody who comes or goes does not start such a wait again. The **pace** of the table (speed, clearing by hand) belongs to
the room and not to `RuleSet`: it changes nothing about the game, so it can change in the middle of one and nobody has to
agree again.

- **People** have a name, no account. A secret cookie recognises them; others only ever see the seat.
- **Someone disappears:** the seat stays theirs. As long as they are away, anyone at the table can let an AI stand in. Only
  whoever is gone for some seconds counts as away, so reloading the page is nothing.

## Development, test and operation use the same program

| | What runs |
| --- | --- |
| Development | `dotnet run --project src/SidiBarrani.AppHost`: server and app with live reload, one overview page |
| Like in operation, locally and in CI | the container image, one container with server and app; the end-to-end tests play against it |
| Operation (later) | the same image, behind a web server for HTTPS, as in angewandte-musiklehre |

## Tests

Each question is answered at the lowest level that can answer it.

| Level | Answers | With |
| --- | --- | --- |
| Rules, players (`tests/`) | Is every rule kept, does every example of `rules.md` come out right, does no view tell too much? | plain calls |
| Room and server (`tests/`) | What does each seat see, what happens by itself and when? | a clock that only moves when told to |
| App (`*.spec.ts`) | Does a touch send the right number, does the screen say the right words, is a card within reach of a finger on a small phone? | a real browser, `testing/example-factories.ts` instead of a server |
| End to end (`app/e2e`) | Do people, app and server work together, with nothing going wrong unseen? | the container; computer, Android (Chromium), iPhone (WebKit), with touch instead of a mouse |

- A layout rule is held by measured positions at a given screen size, never by comparing pictures.
- Test data comes from one place per side: `Examples.cs` and `testing/example-factories.ts`. The flows go through page
  objects (`e2e/pages`), which find everything by the words people read, taken from `texts.ts`.
- The limits for the app's coverage (`angular.json`) only go up. For C# there are none: 96 % of the lines of `Game` were
  covered when 17 of 19 deliberate faults still went unnoticed. What counts is that such a fault turns a test red.

## Technology at a glance

| Question | Decision | Why |
| --- | --- | --- |
| Browser to server | HTTP commands | simple, refusals have a code, described by OpenAPI |
| Server to browser | one open HTTP response per person (server-sent events) | others' moves have to arrive by themselves; no library, no polling |
| API description | OpenAPI, written at every build; the app's types are generated from it | everything is required, "no value" is `null` |
| State | rooms in the server's memory, one server | a running game needs one place that decides; a database could store the logs later |
| Database | none for now | nothing has to survive a restart yet |
| Identity | random id in a cookie, read in one place (`Person`) | a login (Keycloak) would replace this one place; rooms and game stay as they are |
| Development | Aspire starts server and app | one command, one overview page |
| Container | one image, written `Dockerfile`; no compose file generated from Aspire | there is only one service |
| C# | nullable types, sealed records, a union for who holds a seat, extension blocks, central package versions, warnings as errors | |
| Angular | signals, no zone.js, standalone components, no UI library | the table is drawn by hand anyway; about 100 KB transferred |
| Texts | one file in the app | a second language is a second file of the same shape |

## Decisions

- **.NET 11 and Angular 22**, as in the maintainer's other projects. *Rejected:* Blazor (more compact, but without the
  existing tooling, and a page that stands still when a phone loses its connection), TypeScript for everything (rules and
  training could not be one program), Avalonia.
- **A server is needed only to play with others.** Browser to browser would stop for everyone when the host's phone locks,
  10 to 15 % of the connections need a relay anyway, and the host's browser would know all cards.
- **Alone and without internet** works on the computer, where the server runs locally. On the phone the game would have to
  run inside the browser; the same C# code can do that (*measured:* 1.45 MB, ready after 0.5 s), but it waits until wanted.
- **No database.** Rooms live in memory; a restart ends them.
- **Texts** are all in the app, in one file (`texts.ts`). `Game` and `Server` send codes, never sentences.

### Card decks are exchangeable

Each player picks a deck. A deck is a folder with 36 pictures and a back, named the same in every deck, plus a
`deck.json` with its display name, origin and licence:

```json
{ "name": "Französische Jasskarten", "origin": "…", "licence": "…" }
```

A new deck is a new folder and needs no code; the server lists what it finds. The folder name starts with the suits:
`french-jass`, the classic Swiss picture and the default, and `french-bellot`, a free deck with French court cards; later
`swiss-…`. A folder ending in `.local` stays out of git.

### Training in C#

`Training` uses TorchSharp, the C# access to the core of PyTorch. Rules, self-play and learning run in one program,
without a bridge to Python. *Measured:* it runs on the laptop's graphics card, which can judge about 12,000 rounds per
second. The price: fewer examples than in Python, and TorchSharp is still a 0.x version. It is not part of what players
get; `Players` reads the finished network from a file and needs no extra library for it. On a computer without the graphics
card it learns more slowly, and CI only compiles it.

## The AI

### Playing cards by search

Before each card, the AI deals the cards it cannot see at random, many times and always fitting what was played, plays
every deal to the end and takes the card that does best on average. It needs no training and works with every setting. In
two studies, bots that play their cards this way were level with experienced and strong human Jass teams, who took 49.5 %
and 50.5 % of the points ([2020](https://zenodo.org/records/5769551), [2022](https://zenodo.org/records/7828893)); those
bots did not have to bid. *Measured:* with 10 deals per card it takes 64 % of the points against random play, with 100
deals 69 %. After that it grows slowly: 1,000 against 100 deals take 51.3 % ± 0.6.

### Bidding by what it has learned

For every possible answer a trained network says what will be written down in the end, and the AI takes the best one. It has
learned that in millions of rounds, by comparing what it expected with what happened (Deep Monte Carlo). It sees what its seat
sees: the own cards, everything said so far, who leads, and the rules of the table; so one network serves every table. How it
is trained, why this way and how to make it better: `training.md`.

*Rejected:* bidding by a few trial rounds, as before. It misjudges the bidder and calls Sidi wrongly more often than rightly.
Only "Anfänger" still bids like that. *Rejected for now:* a network for the cards. *Measured*, a small one took 60 % of the
points against random play, the search 69 %.

### Partners and secret signals

AIs that only train with copies of themselves develop private codes. In the card game Hanabi, such an AI scored 24.0 with
its copy but 2.5 with a separately trained partner ([Other-Play](https://arxiv.org/abs/2003.02979)). It cannot be ruled
out entirely, but it can be kept small and measured:

- **No hidden channel.** An AI has only its own view, without times. All it can "say" is a bid or a card, which everyone
  sees.
- **Suits are shuffled separately for each seat** during training. The four suits are equal here, so nothing is lost, but
  a code such as "hearts means I have the jack" no longer works.
- **Changing partners** in training, among them the search AI.
- **A test before release** (not done yet): two networks are trained separately. Mixed pairs must do nearly as well as pairs
  of the same network.

### Settings and strength

The settings of an AI are its difficulty: how many deals it tries per card, how well it remembers the cards played, how often
it accepts a slightly weaker card, and whether it bids by the network. A level such as "Anfänger" or "Stark" is a name for one combination.
No setting lets an AI see other players' cards.

### Measuring

Two AIs are compared on the same cards twice, with the teams swapped, so luck cancels out. A new network gets into the app
only if it beats the one that is there, together with a note of how it came about (`Players/Networks/bidding.md`).
