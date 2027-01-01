using System;
using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Server.Rooms;

namespace SidiBarrani.Offline;

/// <summary>
/// A table of one person as it is kept while the page is closed, which a phone does as soon as something else needs its memory. Settings,
/// dealt cards and answers are enough: the rest comes back by playing them again.
/// </summary>
public sealed record KeptRoom
{
    public required string Code { get; init; }

    public required RuleSet Rules { get; init; }

    /// <summary>For every seat how well its AI plays.</summary>
    public required IReadOnlyList<AiLevel> Levels { get; init; }

    public required Pace Pace { get; init; }

    /// <summary>The rounds of the game, the last one as far as it has got.</summary>
    public required IReadOnlyList<KeptRound> Rounds { get; init; }

    public required bool IsTrickCleared { get; init; }

    /// <summary>The table as it is, or null once its person has left it.</summary>
    public static KeptRoom? Of(Room room, Guid person) =>
        room.SeatOf(person) is null
            ? null
            : new KeptRoom
            {
                Code = room.Code,
                Rules = room.Rules,
                Levels = room.Levels,
                Pace = room.Pace,
                Rounds = room.Game is { } game && IsStillNeeded(game, room)
                    ? [.. game.Finished.Append(game.Round).Select(KeptRound.Of)]
                    : [],
                IsTrickCleared = !room.HasFullTrick,
            };

    public Room Restore(Guid person)
    {
        Room table = Room.Open(Code, person, name: "", isShared: false, isListed: false)
            .Agree(person, Rules)
            .ChangeLevels(person, Levels)
            .ChangePace(person, Pace);
        Room played = Rounds.Aggregate(table, Repeated);

        return IsTrickCleared ? played.Cleared() : played;
    }

    // Of a game that is over only the result is left, until its person chooses other rules for the next one.
    private static bool IsStillNeeded(GameState game, Room room) => room.IsPlaying || game.Rules == room.Rules;

    private static Room Repeated(Room room, KeptRound round)
    {
        Deal deal = Deal.FromPack([.. round.Hands.SelectMany(hand => new CardSet(hand).ToList())]);

        return round.Steps.Aggregate(
            room.Deal(deal, round.Opener),
            (table, step) => table.AnswerFor(new Seat(step[0]), new Answer(step[1])));
    }
}
