namespace SidiBarrani.Server.Rooms;

public enum Speed
{
    Slow,
    Normal,
    Fast,
}

/// <summary>How much time the table takes. Not a rule of the game: anybody at the table can change it at any time.</summary>
public sealed record Pace
{
    public Speed Speed { get; init; } = Speed.Normal;

    /// <summary>A full trick lies until somebody puts it away, instead of going by itself after a while.</summary>
    public bool ClearByHand { get; init; } = true;
}
