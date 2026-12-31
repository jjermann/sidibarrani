namespace SidiBarrani.Game.Rounds;

public enum ScoreLineKind
{
    CardPoints,
    InTens,
    Forfeited,
    Bid,
    Doubled,
}

/// <summary>One step from the card points to what is written down.</summary>
public readonly record struct ScoreLine(ScoreLineKind Kind, TeamPoints Points);
