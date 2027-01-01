using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Players.Networks;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

[TestClass]
public sealed class NetworkTests
{
    // So many numbers that the processor cannot take them all in one go.
    private const int Many = 17;

    [TestMethod]
    public void Layer_ShouldAddUpTheWeightsOfItsInputs()
    {
        // Arrange: three inputs, whose weights are one, minus three and two everywhere; a half is added
        NetworkLayer layer = new(Many, [.. Row(1), .. Row(-3), .. Row(2)], Row(0.5f));
        float[] ofMarks = new float[Many];
        float[] ofNumbers = new float[Many];

        // Act
        layer.AddMarks([0, 2], ofMarks);
        layer.AddTo([2, 1, 0], ofNumbers);

        // Assert
        ofMarks.ShouldBe(Row(3.5f));
        ofNumbers.ShouldBe(Row(-0.5f));
        layer.Output([2, 1, 0], Many - 1).ShouldBe(-0.5f);
    }

    [TestMethod]
    public void Output_WithManyInputs_ShouldCountEachOfThem()
    {
        NetworkLayer layer = new(2, [.. Enumerable.Range(0, 2 * Many).Select(number => (float)number)], [1, 2]);

        layer.Output(Row(1), 1).ShouldBe(Enumerable.Range(0, Many).Sum(input => (2 * input) + 1) + 2);
    }

    [TestMethod]
    public void Network_WrittenAndReadAgain_ShouldBeTheSame()
    {
        // Arrange
        NetworkLayer[] layers =
        [
            .. Enumerable.Range(1, 7)
                .Select(number => new NetworkLayer(number, [.. Row(number).Take(number * 2)], [.. Row(0.25f).Take(number)]))
        ];
        MemoryStream file = new();

        // Act
        Network.Write(file, layers);
        Network network = Network.Read(new MemoryStream(file.ToArray()));

        // Assert
        network.Exchanges.ShouldHaveSingleItem().ToSuits.Weights.ShouldBe(layers[3].Weights);
        network.LastOfTable.Added.ShouldBe(layers[6].Added);
    }

    [TestMethod]
    [DataRow("jack 9 ace king queen 10 8", GameType.Hearts)]
    [DataRow("jack 9 ace king queen 10 8", GameType.Clubs)]
    public void NetworkInTheApp_WithAlmostAllTrumps_ShouldBidThatSuit(string ranks, GameType type)
    {
        // Arrange: seven trumps and two cards of the next suit for Anna
        Suit suit = (Suit)type;
        CardSet hand = CardSet.Of(ranks.Split(' ').Select(rank => Card.Parse($"{suit.ToString().ToLowerInvariant()}-{rank}")))
            .With(Card.Of((Suit)(((int)suit + 1) % 4), Rank.Six))
            .With(Card.Of((Suit)(((int)suit + 1) % 4), Rank.Seven));
        Playout round = new(RuleSet.House, default, Anna, [hand, CardSet.Empty, CardSet.Empty, CardSet.Empty]);

        // Act
        Answer call = new Look(AiPlayer.Bidding).Best(round);

        // Assert
        call.Bid.ShouldNotBeNull().Type.ShouldBe(type);
    }

    private static float[] Row(float value) => [.. Enumerable.Repeat(value, Many)];
}
