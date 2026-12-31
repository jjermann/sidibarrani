# Training

How an AI thinks, how it learns, and how to make it better. The parts of the app: `architecture.md`.

> Numbers marked *measured* come from the maintainer's laptop (22 threads, RTX 4060), 2026-12-31.

## Why not like AlphaGo

AlphaGo looks ahead in a tree of moves. That needs the whole board in sight. Here three hands are hidden, two of them belong to
opponents and one to a partner, and before the cards there is a bidding in which everybody says something about their hand.
For such games there are two proven ways, and we use each where it is strong:

| | How it works | Used for |
| --- | --- | --- |
| **Search** | Guess the hidden cards many times, always fitting what was played; play every guess to the end; take the card that is best on average | playing cards |
| **Learning** | Play millions of rounds and remember what came of each answer (Deep Monte Carlo) | bidding |

A search alone bids badly: *measured*, when it gave a bid of the others a chance of 20 to 30 %, the bid was made in 60 % of the
cases, because its quick trial rounds treat the bidder too badly. A network learns from what really happened.

## What a bid tells

What a bid means depends on how the others bid, and that changes while they learn. So it goes in generations:

1. The cards are played by the search, which is decent from the start. So the bidding is learned alone, on **finished deals**:
   deals that the search has played to the end once in all six game types. Whoever bids on them learns at once what it would
   have brought. *Measured:* finished deals are true to real rounds (the bidders make 108.4 points on them, 108.5 in rounds
   that are really played).
2. The first partner is a **stand-in** for the search: a quick network that bids like it. Its bids mean what they say. A
   network that only meets itself learns a language of its own: *measured*, such a one lost 26.6 tens per round against the
   search, although it was fine among copies of itself.
3. Every later generation practises with the stand-in, with earlier generations and with itself, as partner and as opponent.

The network sees the whole bidding: what every seat has bid in every game type, who has passed, the highest bid, the question,
who leads, and the rules of the table (`BiddingSight`). It sees nothing that is not in the view of its seat.

## What came of it

The network in the app, after 27 minutes of preparation and learning on 30,759 finished deals, against the search that bid
before it; same cards, teams swapped, both playing cards alike (`src/SidiBarrani.Players/Networks/bidding.md`):

| | House rules | Published rules |
| --- | --- | --- |
| tens written more per round | **+18.5 ± 2.8** | **+6.9 ± 1.2** |

These numbers only say that it beats the old AI, not that it plays well: the maintainer still found it weak on 2026-12-31.

79 % of its Sidis are right (the search: 45 %). A second generation was not measurably better than the first (+0.9 ± 1.9): more
of the same will not help much, see "Making it better".

## Doing it

In the root of the repository; everything lands in `artifacts/training/`, which git ignores. With an NVIDIA card, add
`-p:Cuda=true` before the `--` (a download of several gigabytes the first time).

```
dotnet run -c Release --project src/SidiBarrani.Training -- deals 30
dotnet run -c Release --project src/SidiBarrani.Training -- stand-in 10
dotnet run -c Release --project src/SidiBarrani.Training -- learn first 15
dotnet run -c Release --project src/SidiBarrani.Training -- learn second 30 first
dotnet run -c Release --project src/SidiBarrani.Training -- compare second Strong
```

While a network learns, a page shows its curve (`artifacts/training/second.html`, open it in the browser and reload): how much it
writes per round against the stand-in, how many of its bids are made, how many of its Sidis are right.

**Bidding or playing?** `compare` tells them apart, because the levels differ in one thing at a time: `Strong` against `search`
differs only in the bidding, `Strong` against `Good` mainly in how long the AI thinks about a card.

The number is always the minutes. `compare` plays every deal twice with the teams swapped, so luck cancels out, and gives the
difference in tens per round with its margin.

**Into the app** goes a network only if it beats the one that is there by more than the margin, under the house rules and the
published ones: copy it to `src/SidiBarrani.Players/Networks/bidding.network` and write down in `bidding.md` beside it how it came
about.

## Making it better

| Lever | What to expect |
| --- | --- |
| More minutes, a further generation | costs nothing but time, but little to gain: the second was hardly better than the first |
| More finished deals | when a network does well in practice and worse in `compare`: it knows its deals by heart |
| Other partners | more kinds of them make it more robust against people |
| More in sight, for example the score near the end of a game | a new number in `BiddingSight`; all networks have to be trained again |
| **Reading the bids while playing cards** | the next big step, see below |

**Reading the bids while playing cards.** Whoever has bid Obenabe probably holds aces. Today the search uses that only roughly: of
three guesses it takes the one that fits the bids best. The trained network knows more: it can say how likely somebody with a
certain hand would have bid exactly like that. Guesses that explain the whole bidding would then count more than others.

## Difficulty

An AI is made weaker by letting it think less, not by letting it cheat for or against you:

| Level | Guesses per card | Remembers | Bids |
| --- | --- | --- | --- |
| Anfänger | 5: plays by intuition | 30 % of what was shown | by a few trial rounds |
| Gut | 30 | 80 % | with the network |
| Stark | 200 | everything | with the network |

*Measured*, house rules: "Stark" writes 4.1 ± 1.9 tens more per round than "Gut", "Gut" 28.4 ± 3.8 more than "Anfänger".
