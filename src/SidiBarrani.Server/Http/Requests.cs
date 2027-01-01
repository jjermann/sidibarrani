using System.Collections.Generic;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Server.Rooms;
using SidiBarrani.Server.Screens;

namespace SidiBarrani.Server.Http;

/// <summary>A new table with what its person chose last.</summary>
/// <param name="Name">What the others will call this person; alone it is not read.</param>
/// <param name="IsShared">Whether others can come; otherwise it is a table for one person and three AIs.</param>
/// <param name="IsReady">Whether this person wants to play at once.</param>
/// <param name="Preset">The rules by their name, so that they are what goes by it today.</param>
/// <param name="Rules">This person's own rules, for <see cref="RulePreset.Custom"/>; otherwise not read.</param>
/// <param name="Levels">For every seat how well its AI plays.</param>
/// <param name="Pace">The pace of the table, or null for the usual one.</param>
public sealed record OpenRoomRequest(
    string Name,
    bool IsShared,
    bool IsReady,
    RulePreset Preset,
    RuleSet? Rules,
    IReadOnlyList<AiLevel> Levels,
    Pace? Pace);

public sealed record RoomOpened(string Code);

/// <summary>For every seat how well its AI plays.</summary>
public sealed record LevelsRequest(IReadOnlyList<AiLevel> Levels);

public sealed record SitRequest(string Name, Seat Seat);

/// <summary>Names the rules that somebody agrees to: they may have changed a moment before.</summary>
public sealed record ReadyRequest(bool IsReady, RuleSet Rules);

public sealed record AnswerRequest(int Answer, int Moment);

public sealed record ClearTableRequest(int Moment);

public sealed record ListingRequest(bool IsListed);
