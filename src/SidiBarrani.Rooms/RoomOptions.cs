using System;

namespace SidiBarrani.Rooms;

/// <summary>Everything that takes time, at normal speed: the game itself knows no clock. And what depends on the place it runs.</summary>
public sealed class RoomOptions
{
    /// <summary>How long an AI waits before it answers, however long it thought: its pace tells nothing.</summary>
    public required TimeSpan AiPause { get; init; }

    /// <summary>How long a full trick lies on the table, unless it is put away by hand.</summary>
    public required TimeSpan TrickPause { get; init; }

    /// <summary>How long a person can think about a Sidi out of turn before "nothing" is assumed.</summary>
    public required TimeSpan SidiPause { get; init; }

    /// <summary>How long the table waits for an answer before its person counts as away: a frozen phone still looks connected.</summary>
    public required TimeSpan Patience { get; init; }

    /// <summary>How long a connection can be gone before its person counts as away: reloading the page is not leaving.</summary>
    public required TimeSpan AwayAfter { get; init; }

    /// <summary>How long a room stays when nobody who has a seat is there.</summary>
    public required TimeSpan EmptyRoomLife { get; init; }

    /// <summary>
    /// Whether the start page shows new tables from the beginning, for a server at home: whoever opens the app there is a friend.
    /// </summary>
    public bool ListsNewRooms { get; init; }

    /// <summary>The folder for finished rounds, so that one can look later at what the AIs did; null keeps none.</summary>
    public string? KeptRounds { get; init; }

    /// <summary>Binding leaves out what is missing without a word, and then rooms would vanish at once.</summary>
    public bool IsComplete => Patience > TimeSpan.Zero && AwayAfter > TimeSpan.Zero && EmptyRoomLife > TimeSpan.Zero;
}

public static class Speeds
{
    extension(Speed speed)
    {
        /// <summary>By how much the AIs and a full trick take longer or shorter. A person always has the same time.</summary>
        public double Factor => speed switch { Speed.Slow => 1.6, Speed.Fast => 0.5, _ => 1 };
    }
}
