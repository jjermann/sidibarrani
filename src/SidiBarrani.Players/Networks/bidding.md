# bidding.network

What every call in the bidding brings, and who holds the hidden cards. How such a network is made: `docs/training.md`.

| | |
| --- | --- |
| Version | 3, 2026-12-31 |
| Trained with | `learn first 20`, from nothing and without partners, 3.0 million rounds (RTX 4060) |
| Rules | changing: half house rules, a fifth published rules, the rest at random; any score |

**Results** of the bidding alone, in tens written more per round, with 95 % confidence:

| Against | House rules | Published rules |
| --- | --- | --- |
| version 2, trained the same way for 5 minutes | +3.8 ± 0.2 | +4.4 ± 0.1 |
| version 1, trained on finished deals | +7.4 ± 0.5 | +8.2 ± 0.3 |

The whole AI, bidding by version 2, wrote 5.3 ± 1.5 tens more per round than the AI with version 1 (house rules, 1,104 deals).

**Known limits:** it has practised only with itself, so it may misread what people mean by a bid.
