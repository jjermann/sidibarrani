# bidding.network

What every call promises, and who holds the hidden cards. How such a network is made: `docs/ai.md`.

| | |
| --- | --- |
| Version | 4, 2027-01-01 |
| First | 8 hours on its own, 108 million rounds, whose tricks were still calculated with open hands (the program of 31 December 2026, partners `first` and `second`) |
| Then | 85 minutes together with the cards, 13 million rounds, every bid judged by what really came of it: `learn joint1 85 from=night+cards1 rate=5e-4 repeats=2 tries=0.05 partners=app+a128`, with version 3 and a card network of five minutes as strangers at the table |
| Last | 25 minutes more, both together, now with every rule practised on its own: `learn joint2 25 from=joint1 rate=2e-4 repeats=2 tries=0.05 partners=app+a128` |
| Rules | changing: half house rules, a fifth published rules, the rest at random; any score |
| Not practised yet | five inputs that came later and have no weight so far: the lowest bid of the table (two) and which of the others are strangers (three). It answers as if it did not see them |
| Computer | a laptop with an RTX 4060 |

**Results** in tens written more per round, with 95 % confidence:

| | House rules | Published rules |
| --- | --- | --- |
| the 8 hours against version 3, bidding alone | +2.8 ± 0.2 | +2.4 ± 0.1 |
| the 85 minutes against the state before, both networks at first sight | +4.7 ± 0.2 | +3.9 ± 0.2 |
| the last 25 minutes against the state before, both networks at first sight | +0.3 ± 0.2 | +0.2 ± 0.1 |

How strong the whole AI is: `cards.md`.

**Known limits:** it has practised only with others of its kind, so it may misread what people mean by a bid.
