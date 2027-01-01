# The AI

How an AI thinks, what it has learned, and how to train it. The parts of the app: `architecture.md`.

## How it plays

**At first sight** (`FirstSight`). Two networks have learned the game, one the bidding and one the cards. They say what every possible
answer promises, and for every hidden card who probably holds it: whoever has bid Obenabe has aces, and whoever throws the ten of hearts
away early hardly has the ace.

**Then it thinks** (`ThinkingPlayer`), about a bid or a Sidi as well as about a card. Three hands are hidden, so it thinks in guesses:

1. **Guess.** It deals the hidden cards many times, likely hands more often, always fitting what was played (`HiddenHands`).
2. **Let it go on.** After every answer that is worth a thought, each guess goes on to the end of the round, everybody answering at first
   sight (`Playout`). As at the table nobody in there knows more than their own hand and what was said and played.
3. **Give the answer that does best on average.** Answers that fall clearly behind are given up early, so most of the time goes into the
   close decisions. The first sight counts as well, like some guesses more.

What counts as best is the **chance to win the game** (`WinChance`), not the points of the round. At 0 : 0 that is nearly the
same. Near the end a few points can be worth more than a Match, and a team far behind takes risks.

An AI never thinks longer than the table waits for it anyway, so its pace tells nothing.

## What it has learned

- **What it sees** (`Sight`): its own hand, everything said so far, the score, and where the rules of the table differ from the house
  rules. In the tricks also where every card is: played by whom, when and how, or still out and who may have it. Nothing that is not in
  the view of its seat.
- **All suits are equal.** The same part of a network looks at each of the four suits. What it learns about hearts it knows about
  clubs, and a suit can never become a secret signal between partners.
- **It learns by playing against itself** (`Learner`), thousands of tables at the same time, on new deals all the time and from nothing.
- **It always compares answers on the same deal.** Of some of its choices it finds out what every card would have brought, or another
  call: everybody plays the round on to its end as well as they can by then. So the luck of the cards cancels out, as when a tournament
  plays every deal twice. And a bid is worth what really comes of it at the table, not what it could bring if all hands lay open.
- **It practises with changing rules and any score**, so the same networks serve every table and every stage of a game.
- **Earlier ones can sit at its tables**, as partners and as opponents. Then it also understands others than itself.

How good the networks in the app are, and how they came about: `bidding.md` and `cards.md` in `src/SidiBarrani.Players/Networks/`.

## Training it

In the root of the repository; everything lands in `artifacts/training/`, which git ignores. An NVIDIA graphics card is used if
there is one; without one it takes many times as long.

```
dotnet run -c Release --project src/SidiBarrani.Training -- learn first 120
dotnet run -c Release --project src/SidiBarrani.Training -- learn second 90 from=first rate=5e-4 tries=0.05 partners=first
dotnet run -c Release --project src/SidiBarrani.Training -- compare second app
dotnet run -c Release --project src/SidiBarrani.Training -- duel second:320 app:320 10
```

`learn` trains both networks, or only one of them (`only=cards`), from nothing or from earlier ones. With `against=app` a page shows
meanwhile how it does (`artifacts/training/<name>.html`, reload it in the browser). `compare` lets two play against each other at first
sight, on thousands of deals in a minute. `duel` lets them think as they do in the app: that is what counts, but it takes long.

**Into the app** go networks only if they beat the ones that are there by more than the margin, under the house rules and the
published ones: copy them to `src/SidiBarrani.Players/Networks/` and write down beside them how they came about. What a network sees and
says is part of its file: after a change of `Sight` or `Network` it has to be trained anew.

## Difficulty

Every level has learned the same and sees the same; none cheats for or against you. "Stark" thinks. "Gut" answers at first sight.
"Anfänger" does that too, but carelessly: small mistakes slip out often, big ones rarely (`AiSettings`).
