# C# / .NET Coding Rules: this app

What holds only here, on top of `backend-style.md`, the general rules.

- **Speed before style in three places.** `CardPlay`, `CardSet` and `NetworkLayer` are asked millions of times while an AI thinks or learns.
  They may trade style for speed; everything around them may not.
- **Codes, never sentences.** `Game` and `Rooms` send enum names and numbers. Every word a player reads is in the app's `texts.ts`.
- **Chance and time come from outside:** a `Deal`, a `Random`, a `TimeProvider`, and for a table its `IDealer`. So every round can be repeated, and no test has to wait.
- **Plain values.** What changes is a new record (`Room`, `Round`, `GameState`). Only `RoomHost` and `RoomRegistry` keep a state.
- **Different here than in the general rules:** small types of one family share a file (`RoomCommand`, `RoomScreen`); a short record lists its values in
  brackets (`record HandCard(string Card, int? Answer)`); options carry their usual values instead of being `required` (`RoomOptions`); a test of a few
  lines does without the marks of its phases; and what counts for the coverage are tested methods (`check.sh`).
- Tests talk about Anna, Beat, Carla and Dario on seats 0 to 3, and take their data from `Examples.cs`.
