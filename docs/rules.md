# Rules of the game

What Sidi Barrani is in this app: how a game runs, what can be set, and the two presets, house rules and published rules.

> **Sources.** *Code*: the version of 2019 (`archive/2019-avalonia-client-server`); that of 2018 plays the same way.
> *Pagat*: <https://pagat.com/jass/sidi_barrani.html>. *JassWiki*: <https://jasswiki.ch/varianten/sidi-barrani/>.
> "How a game runs" is common to the code and Pagat; where they differ, there is a setting.
>
> **Status.** Confirmed by the maintainer on 2026-12-31, with undertrumping as below. Every row is a setting (`RuleSet`),
> except Weisen and Stöck, which come later.

## How a game runs

1. **Table.** Four players in two teams, partners opposite each other. Everything runs counter-clockwise. 36 cards, six to
   ace in ♥ ♠ ♦ ♣, nine for each player.
2. **Bidding.** Each round, the right to speak first moves on by one seat. In turn, players bid or pass. A bid names a
   number of points and a game type: one suit as trump, **Obenabe** (no trump, high cards win) or **Undenufe** (no trump,
   low cards win). Every bid must name more points than the one before; the game types are equal in rank. Partners may
   outbid each other.
3. **Sidi and Barrani** (doubling and redoubling). Either opponent of the highest bidder may call Sidi, also out of turn.
   From then on nobody can bid; only the bidding team can answer, with Barrani or by passing.
4. **The bidding ends** when the other three have passed in a row (after a General: both opponents), when both players of
   the bidding team have passed on a Sidi, or at once with a Barrani.
5. **Nine tricks.** Follow suit, or play a trump, even if you could follow. Whoever has no card of the suit may play any
   card. If trump is led, trump must be played, unless your only trump is the jack (Puur). The highest trump wins the
   trick, otherwise the highest card of the suit led; the winner leads the next one.
6. **Points.** The table below, plus 5 for the last trick: 157 in every round. A team that takes all nine tricks has made
   a **Match** and gets 257.
7. **Result.** The bid is made if the bidding team has at least that many card points, counted exactly.
   *Made:* the bidding team scores its card points plus the bid, the other team its card points.
   *Failed:* the other team scores its card points plus the bid.
8. **The game ends** after the round in which a team reaches the target.

| Points | 6 | 7 | 8 | 9 | 10 | J | Q | K | A | Order, highest first |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Trump | 0 | 0 | 0 | 14 | 10 | 20 | 3 | 4 | 11 | J (Puur) 9 (Näll) A K Q 10 8 7 6 |
| Other suits | 0 | 0 | 0 | 0 | 10 | 2 | 3 | 4 | 11 | A K Q J 10 9 8 7 6 |
| Obenabe | 0 | 0 | 8 | 0 | 10 | 2 | 3 | 4 | 11 | A K Q J 10 9 8 7 6 |
| Undenufe (house rules) | 11 | 0 | 8 | 0 | 10 | 2 | 3 | 4 | 0 | 6 7 8 9 10 J Q K A |

## Settings

A table can mix these freely; the presets are only starting points.

| Setting | House rules (Code) | Published rules (Pagat) | Also played |
| --- | --- | --- | --- |
| The first card is played by | the player who spoke first, even if they passed | the highest bidder | |
| Sidi and Barrani multiply | the whole result of the round | only the bid | |
| After a failed bid, the bidding team scores | nothing | its card points | |
| After a made Barrani, the other team scores | nothing | (no Barrani) | its card points (JassWiki) |
| Both teams reach the target in the same round | the winner of that round wins: the bidding team if it made its bid, otherwise the other team | the higher total wins; if equal, one more round | |
| Undertrumping: a lower trump on a higher one, after another suit was led | only with nothing but trumps, then any of them | the same | without a card of the suit; always |
| Nobody bids | new deal, the next player speaks first | new deal, the next player speaks first | same dealer again (JassWiki) |
| Doubling | Sidi ×2, Barrani ×4 | double ×2 | none; ×2 and ×4 (JassWiki) |
| Sidi is possible until | that opponent has passed on the bid | the next player has spoken | |
| Lowest bid | 40 | 40 | 50 (JassWiki), 60 |
| Bid steps | 10 | 10 | 5 (JassWiki) |
| Bids above 150 | 157 (all points, written as 16; the maintainer's round, not in the code), Match (257), General (500) | 157, Match (257) | 157 is the highest, a Match has no bonus (JassWiki) |
| Game types | all six | all six | trump only |
| After passing | may bid again | may bid again | out for this round (JassWiki) |
| 11 points in Undenufe for | the six, the ace has 0 | the ace, the six has 0 | |
| Counting | in tens, rounded from 5 upwards | exact points | |
| Target | 2000 points, that is 200 tens | 2000 points | 1500, 2500 |
| Weisen | off (missing in the code) | on | off |
| Stöck | off (missing in the code) | on | off |

- **Without a bonus for the Match** there is no General either. Whoever switches the General on again gets the bonus back with it.
- **General:** one player takes all nine tricks alone. It counts 500, in the code even when it was not bid. No published
  source knows it.
- **A made Barrani gives the others nothing:** otherwise a team that needs few points could win near the end just by saying Sidi. House
  rules are meant to keep a game open until the last round.
- **Weisen** (Pagat): three cards in sequence 20, four 50, five or more 100; four tens, queens, kings or aces 100; four
  jacks 200. Only the team with the best single Weis scores, and it scores all of its own.
- **Stöck** (Pagat): king and queen of trump in one hand, 20. Neither Weisen nor Stöck count towards the bid.
- **Not offered:** Pagat's "double game" (the losers stay below 1000), which is only a name for a clear win.

## Scoring by example

The first number is the bidding team. House rules count in tens.

| Bid and card points | House rules | with Sidi | with Barrani | Published | doubled |
| --- | --- | --- | --- | --- | --- |
| 100, made with 113 : 44 | 21 : 4 | 42 : 8 | 84 : 0 | 213 : 44 | 313 : 44 |
| 100, failed with 96 : 61 | 0 : 16 | 0 : 32 | 0 : 64 | 96 : 161 | 96 : 261 |
| 100, failed with 99 : 58 (exact points decide) | 0 : 16 | 0 : 32 | 0 : 64 | 99 : 158 | 99 : 258 |
| 100, made with a Match | 36 : 0 | 72 : 0 | 144 : 0 | 357 : 0 | 457 : 0 |
| Match, made | 52 : 0 | 104 : 0 | 208 : 0 | 514 : 0 | 771 : 0 |
| General, made | 100 : 0 | 200 : 0 | 400 : 0 | | |

First row, house rules: 113 is 11 tens, the bid adds 10, together 21; the other team's 44 is 4; Sidi doubles both.
Published: 113 + 100 = 213; doubled, the bid counts 200.

The house columns come from the scoring of the old code, run on 2026-12-31; the published ones are calculated.
