using SidiBarrani.Game.Rules;

namespace SidiBarrani.Game.Rounds;

/// <summary>What the tricks have brought so far: the card points, and one bit for each seat that has won a trick.</summary>
public readonly record struct Outcome(TeamPoints Points, int Winners)
{
    /// <summary>The points that are still to come. The last trick always brings some, so there are none left only after it.</summary>
    public int Left => CardValues.AllPoints - Points.First - Points.Second;
}
