using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players.Networks;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

[TestClass]
public sealed class NetworkTests
{
    [TestMethod]
    public void Network_WrittenAndReadAgain_ShouldWorkOutTheSame()
    {
        // Arrange: 17 inputs, so that the processor cannot take them all in one go; the second layer adds up what is left of the first
        NetworkLayer first = new(17, [.. Enumerable.Range(0, 34).Select(number => number < 17 ? 1f : -1f)], [0.5f, 0.5f]);
        NetworkLayer second = new(2, [2f, 3f], [-1f]);
        MemoryStream file = new();
        Network.Write(file, [first, second]);

        // Act
        float[] values = Network.Read(new MemoryStream(file.ToArray())).Values([.. Enumerable.Repeat(1f, 17)]);

        // Assert: 2 * (17 + 0.5) + 3 * max(0, -17 + 0.5) - 1
        values.ShouldBe([34f]);
    }

    [TestMethod]
    public void Sight_ShouldLookTheSameFromEverySeat()
    {
        // Arrange: the same situation, once for Anna and once one seat further on
        GameState game = GameState.Start(RuleSet.House, SomeDeal(), Anna).With(Anna, Bid(50, GameType.Clubs));
        GameState turned = GameState.Start(RuleSet.House, SomeDeal(), Beat).With(Beat, Bid(50, GameType.Clubs));

        // Act
        float[] sight = BiddingSight.Of(GameView.Of(game, Beat) with { Hand = [] });
        float[] same = BiddingSight.Of(GameView.Of(turned, Carla) with { Hand = [] });

        // Assert
        same.ShouldBe(sight);
        sight.ShouldNotBe(BiddingSight.Of(GameView.Of(game, Carla) with { Hand = [] }));
    }

    [TestMethod]
    public void Sight_ShouldTellSituationsApartThatCallForDifferentAnswers()
    {
        // Arrange
        GameState bid = GameState.Start(RuleSet.House, SomeDeal(), Anna).With(Anna, Bid(50));
        GameState[] games =
        [
            GameState.Start(RuleSet.House, SomeDeal(), Anna).With(Anna, Answer.Pass),
            bid,
            GameState.Start(RuleSet.House, SomeDeal(), Anna).With(Anna, Bid(60)),
            GameState.Start(RuleSet.House, SomeDeal(), Anna).With(Anna, Bid(50, GameType.Obenabe)),
            GameState.Start(RuleSet.House, SomeDeal(), Anna).With(Anna, Bid(RuleSet.MatchPoints)),
            GameState.Start(RuleSet.House, SomeDeal(), Anna).With(Anna, Bid(RuleSet.GeneralPoints)),
            GameState.Start(RuleSet.Published, SomeDeal(), Anna).With(Anna, Bid(50)),
            bid.With(Beat, Answer.Sidi),
            bid.With(Beat, Answer.Pass),
        ];

        // Act
        string[] sights = [.. games.Select(game => string.Join(' ', BiddingSight.Of(GameView.Of(game, Beat))))];

        // Assert
        sights.ShouldBeUnique();
    }
}
