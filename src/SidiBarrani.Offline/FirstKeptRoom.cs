using System;
using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Server.Rooms;

namespace SidiBarrani.Offline;

/// <summary>
/// A table as the first published version kept it: its person could sit on any seat, and every AI had settings and a name of its own. A
/// phone that had that version brings such a text along, however late it comes, so this is only ever read and never changes.
/// </summary>
public sealed record FirstKeptRoom
{
    public required string Code { get; init; }

    public required string Name { get; init; }

    public required Seat Seat { get; init; }

    public required RuleSet Rules { get; init; }

    public required Pace Pace { get; init; }

    public required IReadOnlyList<FirstKeptAi?> Ais { get; init; }

    public required IReadOnlyList<KeptRound> Rounds { get; init; }

    public required bool IsTrickCleared { get; init; }

    public required bool IsReady { get; init; }

    /// <summary>The same table as it is kept today. Its person has the first seat now, and everybody else has moved along.</summary>
    public KeptRoom Today => new()
    {
        Code = Code,
        Rules = Rules,
        Levels = BeginningWithThem(Ais.Select(LevelOf)),
        Pace = Pace,
        Rounds = [.. Rounds.Select(RoundToday)],
        IsTrickCleared = IsTrickCleared,
    };

    private static AiLevel LevelOf(FirstKeptAi? ai) =>
        ai is null ? AiLevel.Strong : Enum.GetValues<AiLevel>().First(level => level.Settings == ai.Settings);

    private KeptRound RoundToday(KeptRound round) => new(
        BeginningWithThem(round.Hands),
        SeatToday(round.Opener),
        [.. round.Steps.Select(step => (int[])[SeatToday(new Seat(step[0])).Number, step[1]])]);

    private Seat SeatToday(Seat seat) => new(seat.StepsAfter(Seat));

    private List<T> BeginningWithThem<T>(IEnumerable<T> bySeat) => [.. bySeat.Skip(Seat.Number), .. bySeat.Take(Seat.Number)];
}

public sealed record FirstKeptAi(AiSettings Settings, string Name);
