namespace SidiBarrani.Game.Rounds;

public readonly record struct TeamPoints(int First, int Second)
{
    public int Of(Team team) => team == Team.First ? First : Second;

    public TeamPoints Plus(TeamPoints other) => new(First + other.First, Second + other.Second);

    public TeamPoints Minus(TeamPoints other) => new(First - other.First, Second - other.Second);

    public static TeamPoints For(Team team, int own, int others) => team == Team.First ? new(own, others) : new(others, own);
}

public static class Teams
{
    extension(Team team)
    {
        public Team Other => team == Team.First ? Team.Second : Team.First;
    }
}
