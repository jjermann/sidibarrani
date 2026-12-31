using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Server.Screens;

public enum RuleGroup
{
    Bidding,
    Doubling,
    Play,
    Scoring,
    End,
}

/// <summary>A setting the app offers. <see cref="Options"/> is empty for one that is on or off.</summary>
public sealed record RuleOption(string Key, RuleGroup Group, bool IsNumber, IReadOnlyList<string> Options);

public sealed record RuleCatalogScreen(RuleSet House, RuleSet Published, IReadOnlyList<RuleOption> Settings);

/// <summary>Which settings the app offers, and in what order: the only place to add one, besides its texts in the app.</summary>
public static class RuleCatalog
{
    public static readonly RuleCatalogScreen Screen = new(RuleSet.House, RuleSet.Published,
    [
        Numbers(nameof(RuleSet.LowestBid), RuleGroup.Bidding, 40, 50, 60, 70, 80, 90, 100),
        Setting(nameof(RuleSet.NoTrumpGames), RuleGroup.Bidding),
        Setting(nameof(RuleSet.Bid157), RuleGroup.Bidding),
        Setting(nameof(RuleSet.General), RuleGroup.Bidding),
        Setting(nameof(RuleSet.AfterPassing), RuleGroup.Bidding),
        Setting(nameof(RuleSet.NobodyBids), RuleGroup.Bidding),
        Setting(nameof(RuleSet.Doubling), RuleGroup.Doubling),
        Setting(nameof(RuleSet.SidiChance), RuleGroup.Doubling),
        Setting(nameof(RuleSet.Multiplies), RuleGroup.Doubling),
        Setting(nameof(RuleSet.OthersKeepPointsAfterBarrani), RuleGroup.Doubling),
        Setting(nameof(RuleSet.FirstCard), RuleGroup.Play),
        Setting(nameof(RuleSet.Undertrumping), RuleGroup.Play),
        Setting(nameof(RuleSet.ElevenInUndenufe), RuleGroup.Play),
        Setting(nameof(RuleSet.Counting), RuleGroup.Scoring),
        Setting(nameof(RuleSet.MatchBonus), RuleGroup.Scoring),
        Setting(nameof(RuleSet.BiddersKeepPointsWhenFailed), RuleGroup.Scoring),
        Numbers(nameof(RuleSet.Target), RuleGroup.End, 500, 1000, 1500, 2000, 2500, 3000),
        Setting(nameof(RuleSet.BothReachTarget), RuleGroup.End),
    ]);

    private static RuleOption Numbers(string name, RuleGroup group, params int[] numbers) =>
        new(KeyOf(name), group, true, [.. numbers.Select(number => $"{number}")]);

    private static RuleOption Setting(string name, RuleGroup group)
    {
        Type type = typeof(RuleSet).GetProperty(name)!.PropertyType;

        return new RuleOption(KeyOf(name), group, false, type.IsEnum ? Enum.GetNames(type) : []);
    }

    private static string KeyOf(string name) => JsonNamingPolicy.CamelCase.ConvertName(name);
}
