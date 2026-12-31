# Review of the new AI, 2026-12-31

What is still open; everything was confirmed by running code unless it says "read". Done: far targets, undertrumping in practice, thinking time,
rounding just before the target.

1. **The tests do not notice a broken AI.** All stayed green when the AI played the worst card or for the other team, when `Look` read the wrong
   seat, when `Foresight` gave a Match to the wrong team, when `CommonSense` was reversed, when the learner said its worst call. Wanted: a few
   endings with one clearly right card, one `Foresight` result worked out by hand, one `WinChance` case with the published rules, one
   `PracticeHall.Step`. `PracticeTests.GainFor` computes its expectation with the code under test.
2. **A General is assumed, not worked out** (`Foresight.cs`): whoever took all tricks so far is expected to take the rest, so a card that hands
   the partner a trick looks as good. Of 100 sure Generals 68 were made. A short search whether that seat can take the rest alone made it 82.
3. **Dead code:** `PerfectPlay.EndOf`, `FirstNeeds`, its parameters `question` and `tolerance`, `Looked`; `Deal.Of`; the hands `Playout.Assume` writes
   into `dealt`, which make `DealtTo` untrue.
4. **The same in two places** (read): `ExactTricks` in `SearchPlayer` and `PracticeDeal` (belongs to `Foresight`), `ShareOfSuits` in `Look` and
   `LearningNetwork` (belongs to `Network`), `FirstLeader` in `Round` and `Playout`.
5. **Texts that are not true** (read): `AiSettings.Guesses` says "before an answer", it is only before a card; "at most" so many guesses in
   `SearchPlayer`, but 20 become 32; the comment on "short-lived views" in the training project.
6. **Names and style** (read): `Yardstick` means two things in `Training`; `room` in `HiddenHands`; overloads (`AiPlayer.For`, `PointsOfFirst`,
   `Playout.Say`); 62 lines longer than 140 characters.
