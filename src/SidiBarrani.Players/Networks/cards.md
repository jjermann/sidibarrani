# cards.network

What every card promises compared with the others, and who holds the hidden ones. How such a network is made: `docs/ai.md`.

| | |
| --- | --- |
| Version | 1, 2027-01-01 |
| First | 100 minutes from nothing, 32 million rounds, 88 million questions: `learn cards1 100 only=cards from=night+nothing` |
| Then | 85 and 25 minutes together with the bidding, see `bidding.md` |
| Not practised yet | the same five inputs as in `bidding.md`, without weight so far: the lowest bid of the table and which of the others are strangers |
| Size | 128 numbers wide. Twice as wide it learned half as fast and was 5.2 ± 0.2 tens behind after five minutes |

**The whole AI** against the one before, which calculated the cards (each deal twice with the sides exchanged, 95 % confidence):

| | Tens more per round |
| --- | --- |
| as in the app, 320 guesses each, house rules, 701 deals | +8.8 ± 2.2 |
| 64 guesses each, published rules, 1,127 deals | +9.0 ± 1.1 |
| with one of those before as partner, against two of them, 1,261 deals | +4.4 ± 1.5 |

These were measured before the last 25 minutes; after them it was +10.4 ± 3.3 as in the app (326 deals).

It wins 79 ± 4 % of whole games (481 games to 2000 points, 64 guesses each, house rules).

**What brings how much,** in tens per round, house rules:

| | |
| --- | --- |
| "Stark" against "Gut": 64 guesses against first sight | +8.2 ± 1.3 |
| "Gut" against "Anfänger": a carelessness of 0.1 | +10.6 ± 0.3 |
| thinking about calls, not only about cards; after the 85 minutes together no longer to be seen: -0.2 ± 3.3 | +3.1 ± 2.0 |
| 256 guesses instead of 64 | +4.7 ± 3.5 |
| tried and left out: preferring guesses that explain the bids of the others | +1.1 ± 3.5 |

All but the first line were measured with the networks before the 85 minutes together.
