using System;
using SidiBarrani.Players;

namespace SidiBarrani.Server.Rooms;

/// <summary>Who holds a seat: a person or an AI. The game itself never sees the difference.</summary>
public union Holder(PersonHolder, AiHolder);

/// <summary>A person. The id is a secret between the person's browser and the server; no view contains it.</summary>
public sealed record PersonHolder(Guid Id, string Name)
{
    public bool IsPresent { get; init; } = true;

    /// <summary>The AI that answers for this person: until they are back, and for somebody new until the next deal.</summary>
    public AiSettings? StandIn { get; init; }
}

public sealed record AiHolder(AiSettings Settings, string Name);

public static class Holders
{
    extension(Holder? holder)
    {
        /// <summary>What the others at the table call them, or null if nobody is there.</summary>
        public string? Name => holder switch { PersonHolder person => person.Name, AiHolder ai => ai.Name, _ => null };
    }
}
