# bidding.network

Which answer in the bidding brings how much. How such a network is made: `docs/training.md`.

| | |
| --- | --- |
| Version | 1, 2026-12-31 |
| Trained with | 30,759 finished deals; stand-in 5 minutes; `learn first 8`; `learn second 14 first` (RTX 4060, 4.0 million rounds) |
| Rules | changing: half house rules, a fifth published rules, the rest at random |
| Size | 100 numbers in, two layers of 384, one value for each of the 256 answers |

**Results**, in tens written more per round, on the same cards with the teams swapped, both sides playing cards alike:

| Against | House rules | Published rules |
| --- | --- | --- |
| the search without a network | +18.5 ± 2.8 | +6.9 ± 1.2 |
| its own first generation | +0.9 ± 1.9 | +0.8 ± 1.2 |

**Known limits:** it does not look at the score, so it does not play differently near the end of a game. Part of the lead under the
house rules comes from punishing the search for calling Sidi too often; against people it will be smaller.
