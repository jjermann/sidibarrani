namespace SidiBarrani.Server.Rooms;

public enum Speed
{
    Slow,
    Normal,
    Fast,
}

/// <summary>
/// How much time the table takes, and whether it counts along. Not a rule of the game: anybody at the table can change it at any time.
/// </summary>
public sealed record Pace
{
    public Speed Speed { get; init; } = Speed.Normal;

    /// <summary>A full trick lies until somebody puts it away, instead of going by itself after a while.</summary>
    public bool ClearByHand { get; init; } = true;

    /// <summary>
    /// The table counts card points and trumps, for everybody to see. What an older version has kept does not name it, and that means off.
    /// </summary>
    public bool CountAlong { get; init; }
}
