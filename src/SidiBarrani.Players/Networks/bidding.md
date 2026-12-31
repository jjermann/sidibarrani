# bidding.network

What every call in the bidding brings, and who holds the hidden cards. How such a network is made: `docs/training.md`.

| | |
| --- | --- |
| Version | 2, 2026-12-31 |
| Trained with | `learn` for 5 minutes from nothing, without partners, 0.8 million rounds (RTX 4060) |
| Rules | changing: half house rules, a fifth published rules, the rest at random; any score |

**Results** against version 1, in tens written more per round, with 95 % confidence:

| | House rules | Published rules |
| --- | --- | --- |
| bidding alone, more than 20,000 deals each | +4.3 ± 0.3 | +5.8 ± 0.2 |
| the whole AI with its new card play, 1,104 deals | +5.3 ± 1.5 | not measured |

**Known limits:** it has practised only with itself, so it may misread what people mean by a bid.
