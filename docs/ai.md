# The AI

How an AI decides, how it has learned that, and how to train it further. The names in brackets are the classes, for those who look into the
code. How good it is at the moment: `bidding.md` and `cards.md` beside the networks in `src/SidiBarrani.Players/Networks/`.

## In short

- An AI is **one player with two networks**. A network is a function with some hundred thousand learned numbers: what a seat sees goes in, and
  for every possible answer comes out how good it is. One network knows the bidding, the other one the cards.
- **It thinks before it answers.** It guesses many times how the hidden cards could lie, lets each guess be played to the end, and gives the
  answer that did best on average.
- **It has learned by playing against itself,** many million rounds, from nothing. It was given the rules and nothing else: no example
  games, no advice.
- **It plays to win the game,** not to make points in a round.

## One player, two networks

There are two because the questions look different. In the bidding one sees nine cards and hears what the others say. In the tricks one has to
keep in mind where each of the 36 cards is. But neither would be any good without the other:

```mermaid
flowchart LR
  B["<b>bidding.network</b><br/>what is each bid worth?"]
  C["<b>cards.network</b><br/>what is each card worth?"]
  B -- "at the table: every bid stays<br/>in sight during the tricks" --> C
  C -- "while learning: a bid is worth what<br/>really came of it in the tricks" --> B
```

- **Whoever plays cards knows the bids.** Somebody who has bid Obenabe has aces; somebody who has only passed has little.
- **Whoever bids knows how well the cards are played.** What "100 Herz" is worth, the bidding network has learned from rounds that the card
  network then played to the end. When the card play improves, higher bids become right. That is why both learn at the same tables.

Both see everything that was said and played in the round. **"First sight"** in the code only means: without trying anything out, like the first
idea of an experienced player.

## How it answers

```mermaid
flowchart LR
  A["<b>First sight</b><br/>how good is every answer,<br/>who probably holds what?"] --> G["<b>Guess</b><br/>deal the hidden cards<br/>as they could lie"]
  G --> P["<b>Play on</b><br/>after each answer, all four<br/>to the end of the round"]
  P -- "up to 320 times" --> G
  P --> W["<b>Answer</b><br/>what did best<br/>on average"]
```

1. **First sight** (`FirstSight`). The networks say how good every answer looks, and for every hidden card who probably holds it: whoever
   throws the ten of hearts away early hardly has the ace.
2. **Guess** (`HiddenHands`). Likely hands are dealt more often, and every guess fits what was played.
3. **Play on** (`Playout`). Each guess goes on after every answer that is worth a thought, all four seats answering at first sight. As at the
   table, nobody in there knows more than their own hand and what was said and played.
4. **Answer** (`ThinkingPlayer`). Answers that fall clearly behind are given up early, so most of the time goes into close decisions. The
   first sight counts too, like some more guesses.

It does this for a bid or a Sidi as well as for a card. It never thinks longer than the table waits for it anyway, so its pace tells nothing.

**What counts as best** is the chance to win the game (`WinChance`). At 0 : 0 that is nearly the same as writing many points. Close to the end it
is not: a few points can be worth more than a Match, and a team far behind takes risks. The balance that makes the bidding difficult is in there
too. Outbidding costs little if the others would have made their bid anyway, unless they answer with a Sidi. Nobody told the AI so; it has
found out how far one can go.

**Levels** (`AiSettings`). All have learned the same and see the same; none cheats for or against you. "Stark" thinks. "Gut" answers at first
sight. "Anfänger" does that too, but carelessly: small mistakes slip out often, big ones rarely.

## How it learns

Thousands of tables play at the same time, always new deals (`PracticeHall`). Every now and then the learner wants to know: what if?

```mermaid
flowchart LR
  T["a choice<br/>at a table"] --> A["card A"] --> E1["played to<br/>the end: +3"]
  T --> B["card B"] --> E2["played to<br/>the end: −8"]
  E1 --> L["<b>lesson</b><br/>A was better by 11,<br/>and who really held what?"]
  E2 --> L
  L -- "the tables go on with<br/>slightly better networks" --> T
```

- **Always on the same deal.** One round says little, most of it is luck. But the luck is the same for every answer, so the difference between
  them is worth learning from. Tournaments do the same when every deal is played twice.
- **All suits are equal.** The same part of a network looks at each of the four suits. What it learns about hearts it knows about clubs, and a
  suit can never become a secret signal between partners.
- **Changing rules and any score,** so the same networks serve every table and every stage of a game.
- **Earlier AIs sit at some of the tables** as partners and opponents, so that it also gets along with others than itself.
- **Steady players.** Single lessons are noisy. At the tables sits the average of the last ones.

Nobody interferes with what it finds good, for example by rewarding high bids: the chance to win already contains all that, and every extra
reward would teach it something slightly different from winning.

**What a network sees** is decided in one place (`Sight`): the own hand, everything said and played, the score, and where the rules of the table
differ from the house rules. Nothing that is not in the view of its seat.

## Training it

In the root of the repository. Everything lands in `artifacts/training/`, which git ignores. An NVIDIA graphics card is used if there is one;
without it, it takes many times as long.

| Command | What it does | It takes |
| --- | --- | --- |
| `learn` | lets networks practise, from nothing or from earlier ones, and saves them again and again | as long as you say, usually hours |
| `compare` | a match at first sight. Nobody thinks, so it manages many thousand deals | seconds |
| `duel` | a match between whole players who think as in the app. This is what counts | an hour for a clear result |

```
dotnet run -c Release --project src/SidiBarrani.Training -- learn next 300 from=app partners=app against=app rate=1e-3 tries=0.05
dotnet run -c Release --project src/SidiBarrani.Training -- compare next app
dotnet run -c Release --project src/SidiBarrani.Training -- duel next:320 app:320 30
```

`app` is the AI in the app. With `against=app` the page `artifacts/training/next.html` shows meanwhile how it does (reload it in the browser).
**To use the computer for something else meanwhile,** put an empty file `artifacts/training/pause` there: the training rests until it is gone.

**The numbers** are in tens written per round, as on the slate: +1 is ten points more for each round than the other side. The winner of a usual
round writes about 17 tens more than the loser. ± is how far off it may be, with 95 % confidence.

**Into the app** go networks only if they beat the ones that are there by more than that, by the house rules and by the published ones: copy
both to `src/SidiBarrani.Players/Networks/` and write down beside them how they came about. What a network sees and says is part of its file, so
after a change of `Sight` or `Network` it has to be trained anew, or given the new inputs with no weight.
