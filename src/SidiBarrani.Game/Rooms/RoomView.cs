using System;
using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Game.Rooms;

public enum HolderKind
{
    Nobody,
    Person,
    Ai,
}

/// <summary>A seat as everybody sees it.</summary>
public sealed record SeatInfo
{
    public required Seat Seat { get; init; }

    public required HolderKind Kind { get; init; }

    public required string? Name { get; init; }

    public required bool IsPresent { get; init; }

    public required bool HasStandIn { get; init; }

    public required bool IsReady { get; init; }

    public required AiSettings? Ai { get; init; }
}

/// <summary>The room as one person sees it. The game is only in it for those who sit at the table.</summary>
public sealed record RoomView
{
    public required string Code { get; init; }

    public required bool IsListed { get; init; }

    public required RuleSet Rules { get; init; }

    public required Pace Pace { get; init; }

    public required IReadOnlyList<SeatInfo> Seats { get; init; }

    public required Seat? Me { get; init; }

    public required bool IsPlaying { get; init; }

    public required bool HasFullTrick { get; init; }

    public required GameView? Game { get; init; }

    public static RoomView Of(Room room, Guid person)
    {
        Seat? me = room.SeatOf(person);

        return new RoomView
        {
            Code = room.Code,
            IsListed = room.IsListed,
            Rules = room.Rules,
            Pace = room.Pace,
            Seats = [.. Seat.All.Select(seat => InfoOf(room, seat))],
            Me = me,
            IsPlaying = room.IsPlaying,
            HasFullTrick = room.HasFullTrick,
            Game = me is { } seat && room.Game is { } game ? GameView.Of(game, seat) : null,
        };
    }

    private static SeatInfo InfoOf(Room room, Seat seat)
    {
        Holder? holder = room.HolderOf(seat);
        PersonHolder? person = holder is PersonHolder someone ? someone : null;

        return new SeatInfo
        {
            Seat = seat,
            Kind = holder switch { PersonHolder => HolderKind.Person, AiHolder => HolderKind.Ai, _ => HolderKind.Nobody },
            Name = holder is AiHolder named ? named.Name : person?.Name,
            IsPresent = person?.IsPresent ?? holder is not null,
            HasStandIn = person?.HasStandIn ?? false,
            IsReady = room.Ready.Contains(seat),
            Ai = holder is AiHolder ai ? ai.Settings : null,
        };
    }
}
