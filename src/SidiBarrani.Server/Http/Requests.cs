using System;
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
    Pace? Pace)
{
    public RoomOpened OpenIn(RoomRegistry registry, Guid me)
    {
        // Tried on a table that nobody sees: what is refused must not leave one behind.
        WithChoice(Room.Open("", me, Name, IsShared, isListed: false), me);
        RoomHost host = registry.Open(me, Name, IsShared);
        host.ExecuteFor(me, room => WithChoice(room, me));

        return new RoomOpened(host.Room.Code);
    }

    private Room WithChoice(Room room, Guid me)
    {
        Room chosen = room.Agree(me, Preset.Rules ?? Rules ?? throw new RefusedException(Refusal.SettingNotPossible))
            .ChangeLevels(me, Levels)
            .ChangePace(me, Pace ?? room.Pace);

        return chosen.GetReady(me, IsReady, chosen.Rules);
    }
}

public sealed record RoomOpened(string Code);

/// <summary>Somebody changes the rules their next tables begin with. Nobody else has to agree, and no table hears of it.</summary>
public sealed record RulesChange(RuleSet Before, RuleSet After)
{
    public CheckedRules Check()
    {
        RuleSet rules = Room.Changed(Before, After);

        return new CheckedRules(rules.Preset, rules);
    }
}

/// <summary>Rules that are possible, and what they are called.</summary>
public sealed record CheckedRules(RulePreset Preset, RuleSet Rules);

/// <summary>For every seat how well its AI plays.</summary>
public sealed record LevelsRequest(IReadOnlyList<AiLevel> Levels);

public sealed record SitRequest(string Name, Seat Seat);

/// <summary>Names the rules that somebody agrees to: they may have changed a moment before.</summary>
public sealed record ReadyRequest(bool IsReady, RuleSet Rules);

public sealed record AnswerRequest(int Answer, int Moment);

public sealed record ClearTableRequest(int Moment);

public sealed record ListingRequest(bool IsListed);
