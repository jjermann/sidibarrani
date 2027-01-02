using System;

namespace SidiBarrani.Rooms;

/// <summary>
/// Everything that takes time, at normal speed: the game itself knows no clock. And what depends on the place it runs. Nothing has to be set:
/// what stands here is the usual, on a server as inside a page.
/// </summary>
public sealed class RoomOptions
{
    /// <summary>How long an AI waits before it answers, however long it thought: its pace tells nothing.</summary>
    public TimeSpan AiPause { get; init; } = TimeSpan.FromSeconds(1.6);

    /// <summary>How long a full trick lies on the table, unless it is put away by hand.</summary>
    public TimeSpan TrickPause { get; init; } = TimeSpan.FromSeconds(2.5);

    /// <summary>How long a person can think about a Sidi out of turn before "nothing" is assumed.</summary>
    public TimeSpan SidiPause { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>How long the table waits for an answer before its person counts as away: a frozen phone still looks connected.</summary>
    public TimeSpan Patience { get; init; } = TimeSpan.FromMinutes(1);

    /// <summary>How long a connection can be gone before its person counts as away: reloading the page is not leaving.</summary>
    public TimeSpan AwayAfter { get; init; } = TimeSpan.FromSeconds(5);

    /// <summary>How long a room stays when nobody who has a seat is there.</summary>
    public TimeSpan EmptyRoomLife { get; init; } = TimeSpan.FromHours(12);

    /// <summary>
    /// Whether the start page shows new tables from the beginning, for a server at home: whoever opens the app there is a friend.
    /// </summary>
    public bool ListsNewRooms { get; init; }

    /// <summary>The folder for finished rounds, so that one can look later at what the AIs did; null keeps none.</summary>
    public string? KeptRounds { get; init; }
}

public static class Speeds
{
    extension(Speed speed)
    {
        /// <summary>By how much the AIs and a full trick take longer or shorter. A person always has the same time.</summary>
        public double Factor => speed switch { Speed.Slow => 1.6, Speed.Fast => 0.5, _ => 1 };
    }
}
