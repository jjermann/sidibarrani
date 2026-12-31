# The AI

How an AI thinks, what it has learned, and how to train it. The parts of the app: `architecture.md`.

## How it plays

**It bids from experience.** A network has learned what every call brings, and the AI makes the best one, at first sight.

**It thinks about the cards** (`SearchPlayer`). Three hands are hidden, so it thinks in guesses:

1. **Read the hands.** From the bidding the same network says for every hidden card how likely each of the others holds it. Whoever has
   bid Obenabe probably has aces.
2. **Guess.** It deals the hidden cards many times, likely hands more often, always fitting what was played (`HiddenHands`).
3. **See how each guess ends** after every card it may play. The first tricks are played by common sense, the last five are worked
   out exactly: the best play when all hands lie open (`Foresight`, `PerfectPlay`).
4. **Play the card that does best on average.** Cards that fall clearly behind are given up early, so most of the time goes into the
   close decisions.

What counts as best is the **chance to win the game** (`WinChance`), not the points of the round. At 0 : 0 that is nearly the
same. Near the end a few points can be worth more than a Match, and a team far behind takes risks.

An AI thinks for 0.7 seconds at most, less than its shortest pause at the table, so its pace tells nothing.

## What it has learned

How the cards fall can be worked out. What a bid tells about a hand, and what it brings, only experience shows. So one network
learns the bidding: for every possible call what it will bring, and for every hidden card who holds it.

- **What it sees** (`Sight`): its own hand, everything said so far, who leads, the score, and where the rules of the table differ
  from the house rules. Nothing that is not in the view of its seat.
- **All suits are equal.** The same part of the network looks at each of the four suits. What it learns about hearts it knows about
  clubs, and a suit can never become a secret signal between partners.
- **It learns by bidding against itself**, on new deals all the time and from nothing. After the bidding the tricks are worked out
  as above, which ends like the same contracts played by strong players.
- **It always compares two calls on the same deal.** What another call would have brought is found out as well. So the luck of the
  cards cancels out, as when a tournament plays every deal twice.
- **It practises with changing rules and any score**, so one network serves every table and every stage of a game.
- **Earlier networks can sit at its tables**, as partners and as opponents. Then it also understands others than itself.

How good the network in the app is: `src/SidiBarrani.Players/Networks/bidding.md`.

## Training it

In the root of the repository; everything lands in `artifacts/training/`, which git ignores. An NVIDIA graphics card is used if
there is one.

```
dotnet run -c Release --project src/SidiBarrani.Training -- learn first 30
dotnet run -c Release --project src/SidiBarrani.Training -- learn second 30 first
dotnet run -c Release --project src/SidiBarrani.Training -- compare second app
```

`learn <name> <minutes> [partners]` trains a network from nothing. While it learns, a page shows how it does against the network in
the app (`artifacts/training/<name>.html`, reload it in the browser). `compare` lets two networks bid against each other on 200,000
deals; `app` is the one in the app.

**Into the app** goes a network only if it beats the one that is there by more than the margin, under the house rules and the
published ones: copy it to `src/SidiBarrani.Players/Networks/bidding.network` and write down in `bidding.md` beside it how it came
about. What a network sees and says is part of its file: after a change of `Sight` or `Network` it has to be trained anew.

**The card play** is not trained. Its yardstick are situations in which it matters which card is played:
`situations 7 5` collects them for five minutes, with seven cards in hand, and `cards 320` says how many card points the AI loses
there with every card against the best one if all hands lay open. Nobody can lose nothing: the best card often depends on hands
that nobody at the table sees.

## Difficulty

An AI is made weaker by letting it think less, not by letting it cheat for or against you: "Anfänger" acts on one guess, "Gut" on
8, "Stark" on up to 320.
