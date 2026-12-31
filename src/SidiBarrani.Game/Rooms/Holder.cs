using System;

namespace SidiBarrani.Game.Rooms;

/// <summary>Who holds a seat: a person or an AI. The game itself never sees the difference.</summary>
public union Holder(PersonHolder, AiHolder);

/// <summary>A person. The id is a secret between the person's browser and the server; no view contains it.</summary>
public sealed record PersonHolder(Guid Id, string Name)
{
    public bool IsPresent { get; init; } = true;

    /// <summary>An AI answers for this person until they are back.</summary>
    public bool HasStandIn { get; init; }
}

public sealed record AiHolder(AiSettings Settings, string Name);
