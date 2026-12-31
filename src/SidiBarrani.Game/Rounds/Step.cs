namespace SidiBarrani.Game.Rounds;

/// <summary>One answer of one seat. The steps and the deal are all it takes to repeat a round.</summary>
public readonly record struct Step(Seat Seat, Answer Answer);
