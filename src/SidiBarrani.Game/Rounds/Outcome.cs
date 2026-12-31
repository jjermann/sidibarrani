namespace SidiBarrani.Game.Rounds;

/// <summary>What nine tricks have brought: the card points, and one bit for each seat that has won a trick.</summary>
public readonly record struct Outcome(TeamPoints Points, int Winners);
