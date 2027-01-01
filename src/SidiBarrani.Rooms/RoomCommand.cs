using System.Collections.Generic;
using System.Text.Json.Serialization;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;

namespace SidiBarrani.Rooms;

/// <summary>Everything a person can do at a table. A new one does not build before <see cref="Room.Do"/> carries it out.</summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "do", InferClosedTypePolymorphism = true)]
public closed record RoomCommand;

public sealed record Sit(string Name, Seat Seat) : RoomCommand;

public sealed record Leave : RoomCommand;

/// <summary>Names the rules that somebody agrees to: they may have changed a moment before.</summary>
public sealed record GetReady(bool IsReady, RuleSet Rules) : RoomCommand;

public sealed record GiveAnswer(int Answer, int Moment) : RoomCommand;

public sealed record ClearTable(int Moment) : RoomCommand;

public sealed record ChangePace(Pace Pace) : RoomCommand;

public sealed record ChangeListing(bool IsListed) : RoomCommand;

public sealed record ChangeRules(RuleSet Rules) : RoomCommand;

/// <summary>For every seat how well its AI plays.</summary>
public sealed record ChangeLevels(IReadOnlyList<AiLevel> Levels) : RoomCommand;

public sealed record ClearSeat(Seat Seat) : RoomCommand;

public sealed record StandIn(Seat Seat) : RoomCommand;
