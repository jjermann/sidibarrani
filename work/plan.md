# Plan

What we change: the steps, the open questions, what is taken over from earlier work. What is true once built moves to
`docs/`; what is finished leaves this file and stays in `git log`.

> **State (2026-12-31):** steps 1 and 2 stand on `feature/restart`, together with much of 3: rules, search AI, server, lobby,
> room setup, rule settings, game table for phone (also on its side) and computer, pace, sounds, tests on every level,
> container, CI.

## Continue here

1. **Play against the new AI** and say what still looks weak: bids, Sidis, or cards, and in which trick. See "AI: what comes next".
2. **Alone on the phone, without internet,** see below.
3. **A presentation of code and architecture** for the maintainer: missed twice, still to be made.
4. **Ready for the internet:** findings 13 and 14 in `work/reviews/code.md`, 3 and 9 in `ux.md`, then "Hosting" below.
5. The rest of both reviews. Start the next work on a new `feature/<name>` from `develop`.

Open with the maintainer:

- **How does your round bid?** Many players use a language: 40, 60, 80, 100 show the Puur of that suit, 50, 70, 90 the Näll with a long
  suit ([Pagat](https://pagat.com/jass/sidi_barrani.html), [JassWiki](https://jasswiki.ch/varianten/sidi-barrani/) also with the number
  of cards and how to help the partner). The AI has found its own meaning of bids. If your round speaks such a language, a player who
  bids like that joins the training, and the AI learns to understand and to speak it.
- **Words in the app:** "Gebot 157" and "Sidi ist möglich" were not understood; all rule settings stay visible except the bid steps.
- **Coverage limit for C#,** 90 %: wanted, not built yet (the test runner has none of its own).
- **Sidi among people:** whoever is faster should win. Built like that, but to be tried with two people.
- **Alone against AIs** one cannot choose the rules first; that takes a table for friends.

## AI: what comes next

How it works now: `docs/training.md`. Ordered by what is expected of it:

1. **The first tricks.** With seven and eight cards in hand it loses about as much per card as the AI before
   (5.8 card points against 5.9), later clearly less (2.8 against 3.9). Working out one trick more takes about six times as long. Ways: a
   faster solver, better common sense, or a network that has learned the first tricks.
2. **Reading the cards.** It knows who cannot follow suit. What a discard or a lead says about a hand it does not use yet.
3. **Do strangers understand each other?** Two networks trained apart from each other, then mixed pairs: they have to do nearly as well
   as pairs of the same network.

Tried on 2026-12-31 and left out:

- **A network for all cards,** learned by playing against itself. After six minutes and 2.5 million rounds it still lost 6.2 points with
  every card in the first tricks, the AI of that time 5.9. It needs hours, and in the last tricks calculating is better anyway.
- **A coach that sees all hands** while the network learns: twice the work, and no better at that age.
- **Thinking about bids by guesses** instead of trusting the first sight: -0.2 ± 2.3 tens per round.

## Alone on the phone, without internet

Wanted by the maintainer for two phones. Today the app needs its server, also for playing alone. The way there:

1. **The game runs inside the page.** The C# code can do that (tried: 1.45 MB, ready after half a second): rooms, rules and AI as they
   are, answering the same commands with the same screens as the server.
2. **The page keeps itself** (service worker and manifest): opened once with internet, then an icon on the home screen. The same link for
   iPhone and Android. It needs HTTPS, but only a place for files, no server of ours.
3. **Thinking must not freeze the table:** in a worker of its own, on one thread. So fewer guesses in the same time; to be measured.

A file to send by mail is possible for Android only (an APK around the same page): iPhones install nothing from a mail.

To look at the game: `npm run build` in `app/`, then in `src/SidiBarrani.Server`:
`dotnet run --no-launch-profile --urls http://localhost:5092 --webroot <repository>/app/dist/sidibarrani/browser`

## Steps

Everything runs locally first; hosting comes last.

| # | Step | Open |
| --- | --- | --- |
| 1 | **Foundation** | CI has not run yet; the findings below |
| 2 | **Playing locally**, alone and together | the rest of the UX review; use the space on tablet and computer (score sheet at the side); spoken bids with an AI voice |
| 3 | **Settings** | measured strength of an AI; own AI settings in the app; how rounds are summed and rounded; when a team may declare victory |
| 4 | **Trained AI** | the bidding is learned and in the app; next see above |
| 5 | **Hosting** at DigitalOcean, see below | whose account, domain |

Later: Weisen and Stöck (extra points only, never part of the bidding or of what an AI aims at), login, team names, Swiss
cards.

## Hosting: what the maintainer's other project has learned

One container behind a web server that ends HTTPS. Caddy gets its certificate alone; nginx with certbot needs three scripts.

- **Streams:** the web server in front must not collect them (nginx: `proxy_buffering off`, long `proxy_read_timeout`), or the
  others' moves arrive late.
- **HTTPS ends in front of our server,** which has to be told (`UseForwardedHeaders`), or the cookie that identifies a person
  goes out without `Secure`.
- **Page policy** (Content-Security-Policy, own files only): needs `inlineCritical: false` in `angular.json`, because the
  built page contains an inline script. That project once stood there unstyled while all tests were green.
- **Images** by version, never a bare `latest`; `restart: unless-stopped`; a size limit for the logs.
- **Before it is public:** a short list of accepted risks, each with what would change the decision. The first: anybody who
  knows the address can open rooms.
- **Phones at home, before any hosting:** sharing a link and keeping the screen on need HTTPS. `npx ng serve --ssl --host
  0.0.0.0` in `app/`, then `https://<computer>.local:4200` (tried on the computer, not on a phone).

## Findings of the reviews, still to be worked in

By priority. The UX and code reviews of 2026-12-31 lie in `work/reviews/`: read them first, then delete them.

1. **A frozen phone counts as present.** Whoever is asked for a minute without answering should count as away, so that an AI
   can stand in.
2. **"Ready" should name the settings it agrees to,** so that nobody agrees to rules that changed a moment before.
3. **`Rooms` belongs in the server, `AiSettings` and levels in `Players`:** `Game` should not know people or AIs.
4. **AIs wait a little longer after a bid** while a person may still call out a Sidi.

## Rules behind the house rules

- **Barrani gives the others nothing:** close to the end a team that needs few points could otherwise win by saying Sidi.
  In general the rules should prevent cheap or random endings and keep the game open until the last round.

## Process: without BMAD

Looked at version 7.3.0 (2026-12-23) in its source, because it is used at work. Not used here: most of it serves
work that several people have to agree on, its own PRD template excludes "a hobby project", it adds 25 skills and a second set of
documents, and its PRD and architecture are archived with a piece of work instead of describing what is. Three of its ideas
are kept: every rule and decision names its origin, assumptions are marked as such, and only the next step is planned in
detail. It can still be added later; `docs/` would stay as it is.

## Taken over from earlier work

| From | Kept | Not kept |
| --- | --- | --- |
| `archive/2019-avalonia-client-server` | The rules and scoring. Two good ideas: every action has a number, and each player gets a view of their own | The code, for the faults below; the Avalonia client |
| `archive/2021-blazor-lobby` | The room as a step of its own before the game | An unfinished rewrite with an unused copy of the 2019 rules |
| `archive/2018-avalonia-prototype` | Nothing new; it confirms the rules | |
| `archive/2022-angular-lobby` | Name only instead of an account; everyone presses "ready" | An early skeleton. Its app sources had been lost and were recovered from a build cache |

A fourth attempt, the folder `SidiBarrani_something`, was an unchanged ASP.NET template and is not stored.

Faults in the code of 2019, each confirmed by running it. They become the first test cases:

- The game crashes when both partners share the nine tricks of a Match (`PlayStage.cs:127`).
- A player who cannot follow suit may always play a lower trump (`StickRound.cs:129`).
- If all four pass, the bidding never ends (`BetStage.cs`).
- The fourth player never opens a game (`GameStage.cs:45`).
- Equal cards are not equal when compared as objects (`Card.cs:32`).

## Taken over from angewandte-musiklehre

- **Now:** the guidelines for Angular, C# and communication (`docs/guidelines/`, unchanged copies), the split into what is
  and what changes, plan instead of tickets.
- **In step 1:** `.editorconfig`, build settings with warnings as errors, central package versions, the lint, format and
  test setup of the app, CI, one file for all texts.
- **After a comparison on all levels (2026-12-31):** specs with factories and stubs, layout held by measured positions, page
  objects, limits for the app's coverage, typed requests, visible errors, compression and caching, a glossary, the reasons
  behind the Dependabot rules, the notes on hosting above.
- **Left out on purpose:** tickets and their skills, Keycloak, PostgreSQL, handlers and repositories, Angular Material and own
  basic components, a spinner, nginx and its scripts, comparing pictures pixel by pixel (tried and dropped there).
