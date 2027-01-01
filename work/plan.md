# Plan

What we change: the next steps, the open questions, ideas. What is true once built stands in `docs/`; what is finished leaves this file
and stays in `git log`.

## Hand-over (2027-01-01, morning)

- `develop` has everything but the version for the phone. CI was green for d304050; the networks of `joint2` came after that.
- `feature/offline` is the version for the phone, on top of `develop`. What is missing there: see below.
- `artifacts/training/` keeps the networks and logs of the night, `artifacts/report.html` explains the whole to the maintainer. Both are
  outside git.
- The other `feature/` branches are contained in `develop` and can go, with their worktrees in temporary folders.

Commits carry no co-author line. Those of 2026-12-31 on GitHub do; taking them out would rewrite `develop` and is for the maintainer to
decide.

## Next, in this order

1. **Play against the new AI,** see the questions below.
2. **Alone on the phone:** an address with HTTPS for the files, then try both phones.
3. **Hosting,** see below.
4. **The AI,** see below.

Later: a successor for `openapi-typescript`, which gets no more updates; the score sheet at the side on tablet and computer, spoken
bids, own AI settings with their measured strength, how rounds are summed and rounded, when a team may declare victory, Weisen and Stöck
(extra points only), login, team names, Swiss cards.

## Open with the maintainer

- **Play against the new AI:** what looks weak, a bid, a Sidi or a card, and in which trick?
- **Do you have signs when bidding?** Some rounds agree that "60 Herz" tells the partner "I have the Herz-Bauer", and "50 Herz" "I have the
  Näll, not the Bauer". Is there something like that in your round, or does everybody bid by feeling? Then nothing is to be done. Known
  signs: 40, 60, 80, 100 show the Puur of that suit, 50, 70, 90 the Näll with a long suit
  ([Pagat](https://pagat.com/jass/sidi_barrani.html), [JassWiki](https://jasswiki.ch/varianten/sidi-barrani/) also with the number of
  cards and how to help the partner). The AI has found its own meaning of bids. If your round speaks such a language, a player who bids
  like that joins the training, and the AI learns to understand and to speak it.
- **Do these read better now?** The head of the table (how it stands on the left, who plays what on the right), the line above the hand,
  the end of a game, the sounds.
- **Coming later:** somebody new gets the seat of an AI at once and plays from the next deal on. The others are not asked. Fine like that?
- **The lobby shows every table for friends** unless one switches that off under "Einladen". On the internet the other way round?
- **Sidi among people:** whoever is faster wins. To be tried with two people.
- **Alone against AIs** one cannot choose the rules first; that takes a table for friends.
- **Shall Claude ask before every push?** That takes four lines in `.claude/settings.json`, and Claude has to be started in this folder:
  settings of a repository only count from there.
- **For hosting:** whose account, which address?

## Alone on the phone, without internet

Wanted by the maintainer for two phones, Android and iPhone. It works in the browsers of the computer, on the branch `feature/offline`:
the C# code runs inside the page, which keeps itself and the running game. Missing:

1. **An address with HTTPS,** only for files, no server of ours. Opened once with internet, then an icon on the home screen.
2. **A look at both phones:** how long an AI thinks there, whether the page survives a locked phone.

## AI: what comes next

How it works: `docs/training.md`, how good it is: `cards.md` beside the networks. Ordered by what is expected of it:

1. **More practice.** Both curves still rose when time was up. Another night, going on from `joint2`.
2. **Learning from its own thinking.** Thinking brings eight tens per round over first sight. If the networks learn from what was
   chosen after thinking, the first sight becomes better, and the thinking that starts from it too. It matters most on a phone.
3. **Understanding people.** With a strange AI as partner it loses nothing, but people bid differently, see the question about signs.

With the next change of `Sight`, after which everything is trained anew: a mark for the lowest bid of the table. It is practised, but an AI
does not see it.

Tried and left out: a network twice as wide (half as fast, far behind after the same time), and guesses chosen by how well they explain
the bids of the others (nothing measurable).

## Hosting: what the maintainer's other project has learned

One container behind a web server that ends HTTPS. Caddy gets its certificate alone; nginx with certbot needs three scripts.

- **Streams:** the web server in front must not collect them (nginx: `proxy_buffering off`, long `proxy_read_timeout`), or the
  others' moves arrive late.
- **HTTP/2 at the web server in front:** without it a browser keeps six connections to a server, every open tab holds one for its stream,
  and with six tabs nothing gets through any more (tried).
- **HTTPS ends in front of our server,** which has to be told (`UseForwardedHeaders`), or the cookie that identifies a person
  goes out without `Secure`.
- **Page policy** (Content-Security-Policy, own files only): needs `inlineCritical: false` in `angular.json`, because the
  built page contains an inline script. That project once stood there unstyled while all tests were green.
- **Images** by version, never a bare `latest`; `restart: unless-stopped`; a size limit for the logs. The workflow that publishes them
  and the skill `security-audit` come along from angewandte-musiklehre then.
- **The AI thinks with half of the processor,** never longer than its pause at the table: on a small server it tries fewer guesses, and is
  weaker.
- **Before it is public:** a short list of accepted risks, each with what would change the decision. The first: anybody who
  knows the address can open rooms.
- **Phones at home, before any hosting:** sharing a link and keeping the screen on need HTTPS. `npx ng serve --ssl --host
  0.0.0.0` in `app/`, then `https://<computer>.local:4200` (tried on the computer, not on a phone).
