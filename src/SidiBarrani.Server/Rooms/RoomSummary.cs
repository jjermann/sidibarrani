using System.Collections.Generic;
using System.Linq;

namespace SidiBarrani.Server.Rooms;

/// <summary>A room as the start page lists it.</summary>
public sealed record RoomSummary
{
    public required string Code { get; init; }

    public required IReadOnlyList<string> Names { get; init; }

    public required int FreeSeats { get; init; }

    public required bool IsPlaying { get; init; }

    public static RoomSummary Of(Room room) => new()
    {
        Code = room.Code,
        Names = [.. room.Holders.Select(holder => holder?.Name).OfType<string>()],
        FreeSeats = room.Holders.Count(holder => holder is null),
        IsPlaying = room.IsPlaying,
    };
}
