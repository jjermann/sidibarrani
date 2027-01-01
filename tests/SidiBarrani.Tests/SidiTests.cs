using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

[TestClass]
public sealed class SidiTests
{
    [TestMethod]
    [DataRow(1, "when it is one's turn")]
    [DataRow(3, "out of turn")]
    public void Sidi_OnceCalled_ShouldCountUntilTheRoundIsWrittenDown(int caller, string _)
    {
        // Arrange: the same cards and the same play, once with and once without a Sidi
        GameState bid = GameState.Start(RuleSet.House, SomeDeal(), Anna).With(Anna, Bid(60));
        GameState doubled = bid.With(new Seat(caller), Answer.Sidi).With(Anna, Answer.Nothing).With(Carla, Answer.Nothing);
        GameState plain = bid.With(Beat, Answer.Pass).With(Dario, Answer.Nothing).With(Carla, Answer.Pass).With(Dario, Answer.Pass);

        // Act
        RoundResult with = PlayToTheEnd(doubled);
        RoundResult without = PlayToTheEnd(plain);

        // Assert
        with.Doubled.ShouldBe(Doubling.Sidi);
        with.CardPoints.ShouldBe(without.CardPoints);
        with.Score.ShouldBe(new TeamPoints(without.Score.First * 2, without.Score.Second * 2));
    }

    private static RoundResult PlayToTheEnd(GameState game) =>
        game.AtRandom(new Random(11), current => !current.Round.IsOver).Round.Result!;
}
