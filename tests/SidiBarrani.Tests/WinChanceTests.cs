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
    public void Chance_OfBothTeams_ShouldAddUpToOne(int own, int others) => (WinChance.Of(own, others) + WinChance.Of(others, own)).ShouldBe(1, 1e-9);

    [TestMethod]
    public void Chance_ShouldGrowWithEveryTenAndCountMoreNearTheEnd()
    {
        WinChance.Of(100, 120).ShouldBeGreaterThan(WinChance.Of(100, 119));
        WinChance.Of(20, 40).ShouldBeGreaterThan(WinChance.Of(180, 200), "twenty tens ahead are worth more when little is missing");
        WinChance.Of(0, 5).ShouldBe(1);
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

    // Anna's team has bid 100.
    private static float GainOf(TeamPoints before, TeamPoints cardPoints, Doubling doubled, Team team) =>
        WinChance.GainOf(
            RuleSet.House,
            before,
            Scoring.Of(RuleSet.House, new Bid(100, GameType.Hearts), Anna, doubled, new Outcome(cardPoints, 0b1111)),
            team);
}
