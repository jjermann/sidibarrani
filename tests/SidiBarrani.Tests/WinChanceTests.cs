using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

[TestClass]
public sealed class WinChanceTests
{
    private static readonly TeamPoints Made = new(113, 44);
    private static readonly TeamPoints Failed = new(96, 61);

    [TestMethod]
    [DataRow(200, 200)]
    [DataRow(30, 180)]
    [DataRow(5, 12)]
    public void Chance_OfBothTeams_ShouldAddUpToOne(int own, int others) =>
        (WinChance.Of(own, others) + WinChance.Of(others, own)).ShouldBe(1, 1e-9);

    [TestMethod]
    public void Chance_ShouldGrowWithEveryTenAndCountMoreNearTheEnd()
    {
        WinChance.Of(100, 120).ShouldBeGreaterThan(WinChance.Of(100, 119));
        WinChance.Of(20, 40).ShouldBeGreaterThan(WinChance.Of(180, 200), "twenty tens ahead are worth more when little is missing");
        WinChance.Of(0, 5).ShouldBe(1);
        WinChance.Of(0, 0).ShouldBe(0.5, "with equal scores over the target one more round decides");
    }

    [TestMethod]
    [DataRow(0, 0)]
    [DataRow(195, 180)]
    [DataRow(3, 197)]
    public void Gain_OfARound_ShouldBeWhatTheOthersLose(int first, int second)
    {
        // Arrange
        TeamPoints before = new(first, second);

        // Act
        float gain = GainOf(before, Made, Doubling.None, Team.First);

        // Assert
        gain.ShouldBeGreaterThan(0);
        GainOf(before, Made, Doubling.None, Team.Second).ShouldBe(-gain, 1e-5);
        GainOf(before, Failed, Doubling.None, Team.First).ShouldBeLessThan(0);
    }

    [TestMethod]
    public void Gain_OfASidi_ShouldNotCountDoubleWhenLessIsEnoughToWin()
    {
        // Arrange: a made bid of 100 writes 21 tens, with a Sidi 42
        TeamPoints far = default;
        TeamPoints near = new(180, 100);

        // Assert
        (GainOf(far, Made, Doubling.Sidi, Team.First) / GainOf(far, Made, Doubling.None, Team.First)).ShouldBe(2, 0.5);
        GainOf(near, Made, Doubling.Sidi, Team.First).ShouldBe(GainOf(near, Made, Doubling.None, Team.First), 1e-5);
    }

    [TestMethod]
    public void Gain_ByThePublishedRules_ShouldCountInPointsAndOnlyDoubleTheBid()
    {
        // Arrange: 100 made with 113 to 44 writes 213 to 44, with a Sidi 313 to 44; failed with 96 to 61 it writes 96 to 161
        TeamPoints far = default;
        TeamPoints near = new(1788, 1000);

        // Act
        float made = GainBy(RuleSet.Published, far, Made, Doubling.None);
        float doubled = GainBy(RuleSet.Published, far, Made, Doubling.Sidi);
        float failed = GainBy(RuleSet.Published, far, Failed, Doubling.None);

        // Assert
        (doubled / made).ShouldBe(269f / 169, 0.2);
        (failed / made).ShouldBe(-65f / 169, 0.1);
        WinChance.Missing(RuleSet.Published, near, Team.First).ShouldBe(22);
        WinChance.Missing(RuleSet.Published, new TeamPoints(1999, 0), Team.First).ShouldBe(1, "a single missing point is still missing");
        GainBy(RuleSet.Published, near, Made, Doubling.Sidi)
            .ShouldBe(GainBy(RuleSet.Published, near, Made, Doubling.None), 1e-5, "both win the game");
    }

    // Anna's team has bid 100.
    private static float GainOf(TeamPoints before, TeamPoints cardPoints, Doubling doubled, Team team) =>
        WinChance.GainOf(RuleSet.House, before, ResultBy(RuleSet.House, cardPoints, doubled), team);

    private static float GainBy(RuleSet rules, TeamPoints before, TeamPoints cardPoints, Doubling doubled) =>
        WinChance.GainOf(rules, before, ResultBy(rules, cardPoints, doubled), Team.First);

    private static RoundResult ResultBy(RuleSet rules, TeamPoints cardPoints, Doubling doubled) =>
        Scoring.Of(rules, new Bid(100, GameType.Hearts), Anna, doubled, new Outcome(cardPoints, 0b1111));
}
