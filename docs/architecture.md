# Architecture

How the app is built and why (the ADD). What it is: `product.md`. The game: `rules.md`. The words: `glossary.md`. What stops whom: `security.md`.

## The parts

```
   the offline half                    the online half
   app (Angular), on the device        app (Angular), fresh from the server
      │ commands    ▲ views               │ commands    ▲ views
      ▼             │                     ▼             │
   Offline, inside the page            Server, over the network
      └────────────────┬──────────────────┘
                       ▼
                     Rooms ───uses──►  Players        Training
                     tables, people,   AI players     AIs play and learn
                     time, screens        │               │
                       └──────────► Game ◄┴───────────────┘
                           rules, rounds, views: pure
```

| Part | Knows | Does not know |
| --- | --- | --- |
| `Game` (C# library) | rules and settings, a round, a game, what each seat may see | who plays, time, network, chance: dealt cards come from outside |
| `Players` (C# library) | how an AI answers a question, knowing only the view of its seat and which of the others are strangers; its networks, settings and levels | rooms, network, other players' cards |
| `Rooms` (C# library) | rooms with their seats, people and whether they are there, the commands and the screens, everything that takes time, and how a table is kept while its page is closed | any rule of the game; the network, so it runs on a server and inside a page. What answers the page instead of a server, `PageServer`, lies here too, because the tests cannot load `Offline` |
| `Server` (ASP.NET Core) | addresses, the cookie that says who somebody is, the files of both halves, limits for requests and pages | what a command does, any rule of the game |
| `Offline` (C# inside the page) | the bridge between the page and `Rooms` | everything else |
| `app` (Angular) | how a view looks and which command a touch means | any rule of the game |
| `Training` (C#, TorchSharp) | how a network learns from many games | rooms, server |

`AppHost` (Aspire) starts server and app together for development.

## Two halves at one address

| | The offline half | The online half |
| --- | --- | --- |
| Address | `/app/`, its own addresses behind a `#` | everything else |
| Comes from | the device, after the first visit: about 10 MB to load, most of it C# | the server, always the newest: about 100 KB to load |
| Decides what counts | `Rooms`, in a worker of the page | `Rooms`, on the server |
| Keeps the running game | the browser | the memory of the server |
| Without internet | goes on as always | says "Keine Verbindung" and tries again |

**One source, built twice:** `main.ts` and `main.offline.ts`. What differs stands behind one seam, `Line`: how to reach the tables, and how to
reach the other half. The start page is the same in both. Each half plays its own way and leads to the other one with one tap: what was wanted
ends the address (`?play`, or `?code` to type one) and happens there at once. Then it goes out of the address, so that neither going back nor
loading anew begins again.

**Nobody leaves for the other half before somebody has answered there** (`wayTo`): the files on the device, or whoever is at the address. Otherwise
one stays and reads why not. That is also how the offline half finds out whether its host has a server of ours: on GitHub Pages there is
none, and everything with friends is grey.

**Each half looks after its own table.** It asks what has become of it, and forgets it once it is gone. Of the other one it knows only the code,
which is enough for "weiterspielen". What a person has chosen counts in both, because one address means one store in the browser.

## What happens when somebody plays a card

```mermaid
sequenceDiagram
  participant A as Anna's phone
  participant S as Server
  participant G as Game
  participant E as every phone at the table
  A->>S: card 5, seen at moment 107
  Note over S: who is it, has she a seat,<br/>is it still moment 107?
  S->>G: seat 0 answers 5
  Note over G: do the rules of this table<br/>allow that card now?
  alt no
    S-->>A: refused, with the reason
  else yes
    G-->>S: the next state, and for each seat what it may see
    S-->>E: everybody their own new screen
  end
```

- **The server decides, the app only draws.** What is not allowed has no number in the app. Somebody who builds their own app gains nothing by
  that: `Room` asks whether this person may do it at this table now, `Round` whether the rules allow the answer.
- **An AI takes the same way.** It gets what its seat may see, and its answer is checked by the same rules.

**The open stream.** A browser can ask, but a server can only answer. So that the moves of the others arrive by themselves, every browser asks
one question when it opens a table, "what does my table look like?", and the server never finishes the answer: whenever something changes it
sends the next complete screen over the same response (server-sent events). If the line breaks, the browser asks again and gets the newest
screen; nothing has to be caught up.

## Where a game lives

**With friends** in the memory of the one running server: `RoomRegistry` keeps the tables, a `RoomHost` runs each of them, its `Room` is the
state. The browser keeps nothing of the game, only what leads back to it: the secret cookie that gets its person the seat, and the code of the
table. **Alone** it is the other way round, see "The offline half".

| What follows from that | |
| --- | --- |
| The server is stateful | Every command and every stream of a table has to reach the process that has it in memory. A second server beside it would not know the table |
| It carries enough | A table that waits costs next to nothing, only an AI that thinks needs the processor. All AIs together get half of it, or the only one there is (`Workers`), and waiting for a turn takes no thread from the commands. So under load the AIs get weaker and nobody waits. Tried with 30 tables on 1 and 2 processors: 95 of 100 commands are done within 0.07 s, and on 2 an AI follows 15 guesses instead of 320 |
| A restart ends the running games with friends | Also an update of the server. What is lost is the score of an evening |

This is on purpose: a running game needs one place that decides who was first, and a game at a table is small and short.

## One question at a time

A round is a sequence of single questions. The state always names exactly one seat that is asked and what it may answer;
the answer leads to the next state. There is no "at the same time" and no clock in the game, so the same course of play
works for people, for AIs and for training:

```
while (!round.IsOver) round = round.Answer(round.Asked, player[round.Asked].Decide(round.ViewOf(round.Asked)))
```

**Sidi out of turn** fits in as a question of its own. After a bid, the opponents get their chance in a fixed order. With
the house rules:

1. The next player speaks as usual: bid, pass or Sidi.
2. If they passed, the other opponent is asked "Sidi or nothing", before the bidder's partner may outbid.
3. The bidder's partner speaks, then the other opponent as usual, again with Sidi.

If a Sidi is only allowed right after the bid, the other opponent is asked first, before the next player speaks.

After a Sidi, the bidder and then the partner are asked "Barrani or nothing". A person may also call out a Sidi or Barrani
without being asked, as long as the settings allow it (`AllowedEarly`); an AI only answers when asked. "Nothing" is not
shown to the others.

## Answers are numbered once

Every possible answer has a fixed number, the same for all settings: 36 cards, pass, nothing, Sidi, Barrani and every bid
from 40 to 155 in steps of 5, 157, Match and General for six game types, in blocks with gaps for later additions. Settings
only decide which numbers are allowed at the moment. A network therefore always has the same outputs, and the log is a list of small numbers.

## Everybody gets a whole picture, and only their own

After every change, each seat gets a new, complete **view**: its own cards, everything public of this round (bids, tricks),
the score, the settings, who is asked, its own allowed answers, and what it could bid if it were asked. The view is built in
one place, `Game`, and it is the only thing that leaves the game: for the browser and the AI alike. What
is not in it cannot be sent, seen or used: other hands, "nothing" answers, times.

A view is a whole picture, not a difference. Reconnecting, a slow phone or a skipped message need no special case: the
newest view is always enough.

An AI sees the present round completely and the score, not the cards of earlier rounds: they are dealt anew every time.

**Beside the view an AI gets one thing that is no part of the game:** which of the others are strangers, with whom it has no agreements. Those
are the people, as everybody at the table sees them (`Room.Strangers`). Who is one is settled when the cards are dealt and stays so for the
round, also if an AI goes on for somebody: what was bid before still was a person's. The networks in the app have not practised with strangers
yet, so it changes nothing so far.

**The app stays simple.** From the view `Rooms` makes a `RoomScreen`: everything seen from one's own seat and already
decided (is it my turn, who is missing, which cards may be played, every step of the result), each possible action with the
number that triggers it. Whether somebody may take a seat, invite, change the rules or let an AI stand in is asked in `Room` alone: the command
refuses by the answer, and the screen offers by it. The app draws and sends numbers back. What has just happened (a card, a call, a Sidi,
somebody who comes or goes, or who switches the counting aid) it reads from two screens in a row: so it can show a movement, a sound or an
announcement, and none of it to somebody who only opens the page.

**Between browser and server** this takes two plain web techniques, described in one OpenAPI document from which the types
of the app are generated:

- **Commands** are HTTP requests. Opening a table gives back its code. Everything that can be done at it is one closed list with one address
  (`RoomCommand`): take a seat, change a setting, answer. A new one does not build before `Room.Do` carries it out. They return nothing but
  success or the reason for a refusal. The reasons are part of the description: a new one does not build in the app before it has its words.
- **Views** come over one open stream per person (server-sent events). The browser reconnects by itself.

Every answer names the **moment** it was meant for (a number that changes with every bid and card). If someone calls Sidi
while a higher bid arrives, the server refuses it instead of applying it to the wrong bid. In the same way "ready" names the rules it
agrees to, and counts for exactly those.

## Settings in one place

`RuleSet` holds every setting, with the presets as ready-made values and a check for combinations that make no sense. When somebody
changes a setting, what does not go with it gives way (`ChangedFrom`), so a table can mix freely. The game asks the setting where the difference arises, each in one place. `RuleCatalog` in
`Rooms` says which ones the app offers and in which group. A new setting is one property, one place in the game, one line in the catalog and
its texts in the app.

The browser keeps the rules that its person has among the settings, and opens every table with them; what is changed at a table stays there. A
change among the settings is checked by the server as at a table (`RulesChange`). The browser names a preset (`RulePreset`) and keeps every value
only of own rules: a preset that gains a setting would otherwise no longer be one for whoever chose it. The own rules stay while a preset is
chosen, and "Eigene" leads back to them. If a table no longer opens with what somebody has chosen, be it rules, a strength or a pace, that is
forgotten, and it opens with the usual and says so.

**AI and settings.** The AI plays by every setting: it has practised with changing ones, and the round that goes on in its mind is played
and written down by the rules of the table.

## A room

A room (`Room`) is as pure as the game: seats, settings, pace, who is ready, the running game. `RoomHost` keeps it in use, puts one change
after the other and sends the views. The log of a game (settings, dealt cards, answers) is enough to repeat it. Where the setting
`Rooms:KeptRounds` names a folder, every finished round is written there, to look later at what an AI did; only the start profile for
development does that (`artifacts/rounds`).

**A seat belongs to a person, or it is free,** and on a free one an AI plays, so nobody places an AI or takes one away. Who sits where is settled
before a game and stays so until it is over. Every seat has an AI with a name and a level from the start. It plays whenever no person does: on
a free seat, and for somebody who is away.

**A table is shared, or it is for one person and three AIs** (`IsShared`). Then nobody else can sit down, nobody is invited, and it is never
listed; everything else is the same room. The screen says which of the two it is, so what shows a table does not have to know where it runs.

**A shared table is hidden:** its link and its code lead there, and the start page lists it once somebody at the table wants that
(`IsListed`). `Rooms:ListsNewRooms` lists new tables from the beginning, for a server at home, where whoever opens the app is a friend; the start
profile for development sets it.

**Whoever is ready** agrees to exactly the rules they have seen, and to playing with whoever is there. Nobody waits for a free seat. If
somebody goes before a game, everybody is asked again: otherwise the cards would be dealt by somebody leaving, with one AI more.

**A full trick lies on the table until somebody puts it away.** There is one table: whoever does it does it for all, and
the last trick can be looked at again at any time. A person who leads the next trick clears the table with that; an AI waits.

**What happens by itself**, and when, is decided in one place, `RoomHost`:

| What | After |
| --- | --- |
| an AI answers | a short pause, twice as long while a person could still call out a Sidi: it depends only on what everybody sees, so it tells nothing |
| silence after "Sidi or nothing" counts as "nothing" | some seconds; everybody sees how many are left |
| a full trick goes | some seconds, unless the table clears by hand; the last one of a game goes after a minute at most, because somebody may have sat down for the next game who does not see it |
| whoever keeps others waiting counts as away: because they are asked, or not ready although somebody else is | a minute: a frozen phone still looks connected |
| a table is closed where nobody who has a seat is connected | twelve hours |

Somebody who comes or goes does not start such a wait again. The **pace** of the table (speed, clearing by hand, counting along) belongs to
the room and not to `RuleSet`: it changes nothing about the game, so it can change in the middle of one and nobody has to
agree again.

- **People** have a name, no account; alone not even that. A secret cookie recognises them; others only ever see the seat.
- **Someone disappears:** the seat stays theirs as long as the game runs. While they are away, anyone at the table can let the AI of the seat
  stand in; it stops with the first thing they do. Only whoever is gone for some seconds counts as away, so reloading the page is nothing.
  Before a game the others can take somebody off who is gone.
- **Someone comes later:** they see who plays and that the game is running, and can sit down as soon as it is over. Rejected: a seat in the middle
  of a game, with cards from the next deal on. It needed a state of its own for somebody who sits there and does not play yet, and it is strange
  when somebody just jumps in.
- **Someone goes:** to the start page, then game and seat stay; or for good, then the seat is free and its AI plays the game to its end. With the
  last person the game is over, or whoever waits for the next one would wait for ever. From the result of a game one only goes for good, and the
  button says so: the others would wait for somebody who has gone home.

## The offline half

In the offline half `Rooms` runs in a worker of the page, and one person plays there against AIs, with every rule, level and deck.
`PageServer` takes the same requests as `RoomEndpoints`, with the same list of commands, and a test checks that it answers the same;
`LineInPage` stands where the network was. What a page has to take care of and a server does not:

| | |
| --- | --- |
| No internet | a service worker (`offline/sw.js`) keeps all files on the first visit; the start page says when they are there. It answers for this half only, so the other one is never older than the server |
| The home screen | one manifest for both halves (`scope` is the folder above), so they stay in one window. What starts from there is this half |
| A new version | comes in the background, whole or not at all: every file has to fit its checksum, because for some minutes the host still hands out older ones, and a mixed version would not start. Then the start page offers it in one line, and whoever does not care gets it with the next start, never in the middle of a game (`KeptFiles`) |
| A phone closes the page whenever it likes | after every screen the table is kept as settings, dealt cards and answers (`KeptRoom`), and the next visit plays them again. What cannot be played again stays aside in the browser, and its person is told |
| Older versions are still on phones, for how long nobody knows | each finds the next one by itself, and may meanwhile lead to a server that is newer. So these stay as they are: the address of the app and of its `sw.js`, how that one answers to a message, the lock, and for the ways between the halves `/api/rooms`, `/?play`, `/?code` and `/app/#/?play`. What an older version has left in the browser nobody has to read, and it never keeps the app from starting or from opening a table: a remembered value of another shape, or with words that are gone, is as if it was not there (`stored`), and a choice that is refused gives way to the usual (`openWithTheUsual`). One test starts from the files that were published first. Rejected: code and tests for every format there ever was |
| A second window would play a second copy | only one plays. The other one says so and can take over (`onlyWindow`, a lock of the browser). A page that is left gives the lock back, and one that the browser brings back from memory starts anew (`startAnewWhenRestored`, in both halves) |
| The tables do not start, or something in them fails | the page says so, and the next request starts them anew with the kept table |
| There is only one thread | an AI that thinks gives way after every guess, or a touch would wait for seconds |

## Development, test and operation use the same program

| | What runs |
| --- | --- |
| Development | `dotnet run --project src/SidiBarrani.AppHost`: server and the online half with live reload, one overview page; the offline half as it was built last into `artifacts/offline` |
| Like in operation, locally and in CI | the two containers of `deploy/`: our image with the server and both halves, and Caddy for HTTPS in front of it; the end-to-end tests play against them |
| Operation | the same two on a small Linux server: `deploy/README.md` |
| The offline half by itself | a folder of files on any host with HTTPS, at the moment GitHub Pages: `docker build --target offline --output artifacts/offline .` |

## Tests

Each question is answered at the lowest level that can answer it.

| Level | Answers | With |
| --- | --- | --- |
| Rules, players (`tests/`) | Is every rule kept, does every example of `rules.md` come out right, does no view tell too much? | plain calls |
| Room and server (`tests/`) | What does each seat see, what happens by itself and when? Does the page answer like the server, does a kept table come back the same? | a clock that only moves when told to |
| App (`*.spec.ts`) | Does a touch send the right number, does the screen say the right words, is a card within reach of a finger on a small phone? | a real browser, `testing/example-factories.ts` instead of a server |
| End to end (`app/e2e`) | Do people, app and server work together, with nothing going wrong unseen? | the site as it runs in operation (`./check.sh e2e`), or this working copy (`npm run e2e`); computer, Android (Chromium), iPhone (WebKit), with touch instead of a mouse. For the offline half by itself (`./check.sh offline`) a file server that goes away or brings the next version, also after the first one that was published |

- A layout rule is held by measured positions at a given screen size, never by comparing pictures.
- Test data comes from one place per side: `Examples.cs` and `testing/example-factories.ts`. The flows go through page
  objects (`e2e/pages`), which find everything by the words people read, taken from `texts.ts`.
- Coverage has its limits, for the app in `angular.json`, for C# in `check.sh`, and they only go up. But what counts is that a
  deliberate fault turns a test red.

## Technology at a glance

| Question | Decision | Why |
| --- | --- | --- |
| Browser to server | HTTP commands | simple, refusals have a code, described by OpenAPI |
| Server to browser | one open HTTP response per person (server-sent events) | others' moves have to arrive by themselves; no library, no polling |
| API description | OpenAPI, written by ASP.NET Core at every build; Orval makes the app's types from it. Both are in git, and CI checks that they are current | everything is required, "no value" is `null`. Only the types: the requests go through `RoomApi`, because one half of the app has no network. Rejected: the generator of openapitools, which needs Java, and Hey API, which has no stable version yet |
| State | rooms in the server's memory, one server | a running game needs one place that decides; a database could store the logs later |
| Database | none for now | nothing has to survive a restart yet |
| Identity | random id in a cookie, read in one place (`Person`) | a login (Keycloak) would replace this one place; rooms and game stay as they are |
| Development | Aspire starts server and app | one command, one overview page |
| Containers | one image with the server and both halves of the app, `Dockerfile` and `deploy/compose.yaml` written by hand, not generated from Aspire | there are only two, and development runs neither of them: to generate the file the AppHost would have to describe both only for that |
| HTTPS | Caddy in front of our server | it gets and renews the certificate by itself, with one line in `deploy/compose.yaml`; nginx would need a file of its own, and for the certificate a second program or an extra module |
| C# | nullable types, sealed records, extension blocks, central package versions, warnings as errors | |
| Angular | signals, no zone.js, standalone components, no UI library | the table is drawn by hand anyway; about 100 KB transferred |
| Texts | one file in the app | a second language is a second file of the same shape |

## Decisions

- **.NET 11 and Angular 22**, as in the maintainer's other projects. Rules, server and training are one program in C#.
- **A server is needed only to play with others.** Browser to browser would stop for everyone when the host's phone locks,
  10 to 15 % of the connections need a relay anyway, and the host's browser would know all cards.
- **One app in two halves,** and each comes with the C# that belongs to it. Rejected: one single build for both. An app that is stored on a device
  can be older than the server, which then might not understand it; and everybody who follows an invitation would first load about 10 MB. Rejected
  too: playing alone on the server as well, a second way to do the same, and one that needs internet.
- **Alone and without internet** the same C# runs inside the page: rooms, rules, AI and screens. That is why `Rooms` is a library of its own,
  without ASP.NET, and what a browser cannot do does not build there. Rejected: a second program for phones, which would be a second game to keep
  right; and compiling the files of the server once more for the page, with the commands listed on either side, where only a test notices a
  forgotten one.
- **No database.** Rooms live in memory; a restart ends them.
- **Texts** are all in the app, in one file (`texts.ts`). `Game` and `Rooms` send codes, never sentences.
- **The QR code** of a link is drawn by 140 lines of our own (`qr-code.ts`): only what a link needs. A library would ship with the app for
  something that never changes; the spec compares ours with one.

### Card decks are exchangeable

Each player picks a deck. A deck is a folder with 36 pictures and a back, named the same in every deck, plus a `deck.json` with its suits, and with
its name, origin and licence as players read them:

```json
{ "name": "Deutschschweizer Karten", "suits": "Swiss", "origin": "…", "licence": "…" }
```

Without a word about its suits a deck has French ones.

A new deck is a new folder and needs no code; the server lists what it finds. `french-jass`, the classic French-Swiss picture, is the default,
`french-bellot` a free deck of poker cards, `swiss-hasle` the cards of German Switzerland. A folder ending in `.local` stays out of git.
Everything in `decks/` is served; what the pictures are made from lies in `art/`.

**A card is shown as it is printed,** at every size, and nothing lies on it. Tried and left out: number and symbol written by the app, in a corner of
the card or beside a smaller picture. That hid parts of the figures and made every deck look worse.

**Names and symbols follow the deck,** in the app alone: the server sends `Hearts` and `hearts-queen`, and whoever plays with Swiss cards reads
"Rosen" and "Rosen Ober" where their partner reads "Herz" and "Herz Dame". `texts.ts` has the names once for each kind of suits (`CARD_NAMES`),
`symbols.ts` the drawings, and `Suits` gives those of the chosen deck. Whatever shows or says a suit asks there, so another deck changes all of it at
once; ESLint keeps everybody else away from the names. No other text names a suit, but has a place for it, which a spec checks. The browser remembers
the decks as the server described them last: so the first thing one sees after a reload is already in the right words. Another language brings its own
names in the same way.

### Training in C#

`Training` uses TorchSharp, the C# access to the core of PyTorch, so that rules, practice and learning are one program. It is not part of
what players get: `Players` reads the finished network from a file and needs no library for it. An NVIDIA graphics card is used if there
is one; CI only compiles it.

## The AI

How it plays, what it has learned and how it is trained: `ai.md`. What it rests on:

- **It learns by playing,** bids and cards alike, and nobody tells it how. Of every answer it only learns what came of it on the same deal
  compared with the others.
- **It thinks with what it has learned.** A guess of the hidden hands is not calculated as if all hands lay open, but played on by
  players who know no more than at a real table.
- **It plays for the game,** not for the points of a round: every result counts by how much it changes the chance to win.
- **One way for all levels.** A weaker AI thinks less and is more careless. No setting lets it see other players' cards.
- **No hidden channel between partners.** An AI has only its own view, without times, and knows who is a stranger. All it can "say" is a bid
  or a card, which everybody sees. All suits are the same to the network, so none can become a signal. Earlier networks practise with it, so
  that it does not only understand itself ([why that matters](https://arxiv.org/abs/2003.02979)).

The methods are known ones: guessing the hidden hands and playing each guess out is how strong programs play bridge and Skat; learning from
the outcome of one's own rounds is how [DouZero](https://arxiv.org/abs/2106.06135) learned DouDizhu; and letting a learned player play the
guesses out improved the best programs for [Hanabi](https://arxiv.org/abs/1912.02318), where partners have to understand each other too.
