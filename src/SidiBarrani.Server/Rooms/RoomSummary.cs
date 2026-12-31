using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Rooms;

namespace SidiBarrani.Server.Rooms;

/// <summary>A room in the list of open rooms.</summary>
public sealed record RoomSummary
{
    public required string Code { get; init; }

    public required IReadOnlyList<string> Names { get; init; }

    public required int FreeSeats { get; init; }

    public required bool IsPlaying { get; init; }

    public static RoomSummary Of(Room room) => new()
    {
        Code = room.Code,
        Names = [.. room.Holders.Select(holder => holder is PersonHolder person ? person.Name : null).OfType<string>()],
        FreeSeats = room.Holders.Count(holder => holder is null),
        IsPlaying = room.IsPlaying,
    };
}
