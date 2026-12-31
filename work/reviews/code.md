# Code review, 2026-12-31

Findings, ordered by severity. The finished ones (1 to 3, 6, 7, 9, 10, 12) are taken out; the numbers stay. Reproduced by running the code, except where it says "read".

- **State:** `5f4b929`; line numbers refer to it. `Room.cs` is `src/SidiBarrani.Game/Rooms/Room.cs`, `RoomHost.cs` and
  `Broadcast.cs` lie in `src/SidiBarrani.Server/Rooms/`.
- **"Tested"** behind a fix means: tried out, the problem was gone, all tests and the end-to-end tests stayed green.
  These fixes lie together in
  `C:/Users/jjerm/AppData/Local/Temp/claude/s/862327265636/scratchpad/review-code/verified-fixes.diff` (a temporary
  folder; 65 lines added, 20 removed; `git apply` works on `5f4b929`). New tests are not in it.
- **Not repeated:** the five findings in `work/plan.md`, and what `ux.md` already says.

## 4. Settings that are refused do not say why

**Where.** `src/SidiBarrani.Game/Rules/RuleSet.cs` (`FirstProblem`), `Room.cs` (`Agree`). The other half of this finding, the
editor showing rules that are not in force, is done.

**Problem.** With the house rules, "Schritte beim Bieten" 5 is refused (because of counting in tens) and "Match zählt 257"
off as well (because of the General). The notice only says "Diese Einstellung ist nicht möglich.". `rules.md` promises "A
table can mix these freely".

**Fix.** Without a Match bonus, let `Agree` switch off what depends on it (`General = None, Bid157 = false`) instead of
refusing, and send the name that `FirstProblem()` already knows with the refusal that remains, so that the app can say which
setting is in the way.

## 8. Wrong options are not noticed

**Where.** `src/SidiBarrani.Server/Program.cs`. The other half, an AI that fails without a word, is done: it is in the log.

**Problem.** `required` has no effect when options are bound. Without the section `Rooms` the server starts with all pauses
at zero and drops a room after a minute without connection.

**Fix.** `Validate(…).ValidateOnStart()` for `RoomOptions`.

## 11. What is allowed is decided twice, and the two already differ

**Where.** `RoomScreenMapper.cs:29` and `:54-57` against `Room.cs`.

**Problem.** `Room` decides whether it carries out a command; the mapper works the same rules out again for the app.
Since `aa91db7` somebody who is away has to be ready before the first round, but `WaitingFor` leaves that person out:
the game does not start and the status line is empty. Taking an AI's seat and changing the level of an AI in a running
game are allowed by the server, while the flags say no. The guideline: "A flag that restates a rule of the data source
is delivered by it, never derived a second time."

**Fix.** `Room` gets `CanSit`, `CanPutAi`, `CanClear`, `CanStandIn` and `WaitingFor`. The commands refuse by them,
`RoomView` carries them, the mapper only copies. This fits the planned move of `Rooms` into the server.

## 13. The container runs as root, does not stop, and takes private decks along

**Where.** `Dockerfile:15-22`, `.dockerignore`, `.github/dependabot.yml`, `Program.cs`.

**Problem.** Since the change of the base image (`3845e58`) the server runs as root. As long as somebody has a page
open it takes 31 seconds to stop; `docker stop` kills it before (exit code 137). Decks in `decks/*.local`, which "stay
on this machine" according to `.gitignore`, are copied into the image and offered to everybody. And the version
`11.0.1` is fixed without Dependabot looking after images, so security updates do not arrive (read, not run).

**Fix (the first three tested; it stops in 3 seconds).** `USER $APP_UID`; `HostOptions.ShutdownTimeout` of 2 seconds,
the browsers reconnect by themselves; `decks/*.local` in `.dockerignore`; `package-ecosystem: docker` in
`dependabot.yml`.

## 14. Wrong input ends as "Internal Server Error" or in the rules

**Where.** `Program.cs:23`, `src/SidiBarrani.Game/Rounds/Seat.cs:32`.

**Problem.** Seat 7 or -1, a missing name or AI level 17 give a 500 and a stack trace in the log. `"doubling": 17` is
accepted and becomes a rule for the whole table, because enums also accept numbers.

**Fix (tested, 400 each time; the API description does not change).** `new JsonStringEnumConverter(allowIntegerValues:
false)`, `RespectNullableAnnotations = true` and `RespectRequiredConstructorParameters = true`, and a check for 0 to 3
in `SeatJsonConverter`.

## 15. Documents that the code does not keep

The first, third and last row were run, the others read.

| Document | Code | Proposal |
| --- | --- | --- |
| `product.md:26`, `architecture.md:99`: a lost connection does not lose the seat | in a running game `Clear` (`Room.cs:89-97`) gives the seat to an AI for good; `canClear` is true at once, and the app offers no way back | refuse in a running game as before, `StandIn` covers it |
| `product.md:14`: a room is listed or reachable by its link only | `lobby.page.ts:56` always lists it | a switch in the setup, or drop the sentence |
| `architecture.md:116`: refusals are described by OpenAPI | `openapi.json` has no code; the app derives `Refusal` from its own texts, so a new code compiles without a text | describe the problem response, `Record<Refusal, string>` for the texts |
| `architecture.md:85-86`: which settings are shown is a matter of the app; a new one is one line there | the server decides (`RuleCatalog`), the app adds the texts | correct the sentence |
| `architecture.md:37-41`: fixed order after a bid | only for the house setting; with "bis der Nächste spricht" the other opponent is asked first | add it |
| `architecture.md:23` and the chapter on the AI: `Training`, the network and the measured strength in the present tense | do not exist yet | mark as planned: "`docs/` says what is" |
| `backend-style.md`: no `#pragma` | three `#pragma warning disable`, which suppress nothing: without them the build is just as clean | delete them |

## Checked and in order

- **Rules:** 6,000 games with random valid settings, calls out of turn and AI answers (393,000 answers). There was
  always somebody to ask and always an end, no exception, and no view showed a hidden card or a "nothing".
- **Scoring:** all 28 values of "Scoring by example" are right.
- **The pace of an AI** tells nothing: it thinks for at most 12 ms and waits 1.6 s.
- **Open points of step 1 in `plan.md`:** on a clean copy `./check.sh` is green, the image builds, and the end-to-end
  tests pass against the container 30 of 30 times without a retry. With Aspire the app answers after 25 s on
  `http://localhost:4200`, but only over IPv6: a check of `127.0.0.1:4200` fails. On this machine an AppHost from 11:05
  still runs (process 62980) and holds port 20080, so every new start fails. Only CI is open.

## Questions for the maintainer

1. Is it fine that the seat of an AI can only be taken between two rounds (finding 1)?
2. May a seat be lost in a running game, for instance to come back from another device, or does it always stay (15)?
3. Should tables for friends stay out of the public list (15)?
