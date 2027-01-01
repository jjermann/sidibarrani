using System;

namespace SidiBarrani.Server.Rooms;

/// <summary>The person who holds a seat. The id is a secret between the person's browser and the server; no view contains it.</summary>
public sealed record Holder(Guid Id, string Name)
{
    public bool IsPresent { get; init; } = true;

    /// <summary>The AI of the seat answers for this person: until they are back, and for somebody new until the next deal.</summary>
    public bool HasStandIn { get; init; }
}
