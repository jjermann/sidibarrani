# Plan

What we change: the next steps, the open questions, ideas. What is true once built stands in `docs/`; what is finished leaves this file
and stays in `git log`.

## Hand-over (2026-12-31, evening)

The maintainer is away for some hours. In this order:

1. **The report** `artifacts/report.html` (outside git, made by hand) misses the architecture; the maintainer has asked for it three times.
   To add, with drawings: tech stack; projects, their responsibilities and important classes (`Room`, `Round`, `Bidding`, `CardPlay`,
   `GameView`; `RoomHost`, `RoomScreenMapper`, `RoomEndpoints`, `Person`; `SearchPlayer`, `Foresight`, `PerfectPlay`, `HiddenHands`, `Look`); the flow of
   a move, of a view and of an AI's answer; where rules are enforced (the domain, `Room` and `Round`, whatever the app sends; `Person` only
   says who it is); containers today and in operation; tests, `check.sh`, CI, Dependabot; what runs where (app, server, tests: Windows and
   Linux, the latter in CI; macOS untried); which review findings are open.
2. **The network of the long training:** `artifacts/training/night.network`, saved every 24 minutes, its log and page beside it. When it is done:
   `compare night app` and `compare second app`; the better one goes into the app as `docs/training.md` says.
3. **The reviews,** see 1 below. Finished: `code.md` 8 and 14, and of 13 all but a look at the running container.
4. **Training on Linux and macOS:** the packages are in, nothing has been tried. A short `learn` in a Linux container shows it.
5. **Alone on the phone,** see below: Android and iPhone.

6. **What was not carried over from angewandte-musiklehre:** the setting against co-author lines in commits had been missed, so compare once more
   and say for each part whether it comes along and why. Seen so far: the rest of `.claude/settings.json` (asks before push, rebase and the
   like), the skills `dependabot` and `security-audit`, `.config/dotnet-tools.json` with the coverage limit for C# and the ReSharper check, a
   `README.md`, the workflow that publishes the container, `docs/guidelines/*-app.md`.

Commits carry no co-author line. Those already on GitHub do; taking them out would rewrite `develop` and is for the maintainer to decide.

From the maintainer's last look at the app: the header and footer, and the end of a game (won or lost), are a bit confusing; the sounds could
be better. An independent review of the new AI was under way; if its findings are not in this file, let it be done again.

## Next, in this order

1. **Work in the reviews,** `work/reviews/code.md` and `ux.md`, first what stands in the way of showing the app to others: joining and
   sharing by link (`ux.md` 3 and 9), the container (`code.md` 13), wrong input (`code.md` 14). Then the rest, and these four:
   - A frozen phone counts as present: whoever is asked for a minute without answering should count as away.
   - "Ready" should name the settings it agrees to, so that nobody agrees to rules that changed a moment before.
   - `Rooms` belongs in the server, `AiSettings` and levels in `Players`: `Game` should not know people or AIs.
   - AIs wait a little longer after a bid while a person may still call out a Sidi.
2. **Alone on the phone, without internet,** on its own branch, see below.
3. **The AI,** see below.
4. **Hosting,** see below.

Later: the score sheet at the side on tablet and computer, spoken bids, own AI settings with their measured strength, how rounds are summed
and rounded, when a team may declare victory, a limit of 90 % for the C# coverage, Weisen and Stöck (extra points only), login, team names,
Swiss cards.

## Open with the maintainer

- **Do you have signs when bidding?** Some rounds agree that "60 Herz" tells the partner "I have the Herz-Bauer", and "50 Herz" "I have the
  Näll, not the Bauer". Is there something like that in your round, or does everybody bid by feeling? Then nothing is to be done. Known signs: 40, 60, 80, 100 show the Puur of that suit, 50, 70, 90 the Näll with a long suit
  ([Pagat](https://pagat.com/jass/sidi_barrani.html), [JassWiki](https://jasswiki.ch/varianten/sidi-barrani/) also with the number of cards and
  how to help the partner). The AI has found its own meaning of bids. If your round speaks such a language, a player who bids like that
  joins the training, and the AI learns to understand and to speak it.
- **Play against the new AI:** what looks weak, a bid, a Sidi or a card, and in which trick?
- **Words in the app:** "Gebot 157" and "Sidi ist möglich" were not understood.
- **Sidi among people:** whoever is faster wins. To be tried with two people.
- **Alone against AIs** one cannot choose the rules first; that takes a table for friends.
- **For hosting:** whose account, which address? And the three questions at the end of `work/reviews/code.md`.

## Alone on the phone, without internet

Wanted by the maintainer for two phones. Today the app needs its server, also for playing alone. The way there:

1. **The game runs inside the page.** The C# code can do that (tried: 1.45 MB, ready after half a second): rooms, rules and AI as they
   are, answering the same commands with the same screens as the server.
2. **The page keeps itself** (service worker and manifest): opened once with internet, then an icon on the home screen. The same link for
   iPhone and Android. It needs HTTPS, but only a place for files, no server of ours.
3. **Thinking must not freeze the table:** in a worker of its own, on one thread. So fewer guesses in the same time; to be measured.

A file to send by mail is possible for Android only (an APK around the same page): iPhones install nothing from a mail.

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
