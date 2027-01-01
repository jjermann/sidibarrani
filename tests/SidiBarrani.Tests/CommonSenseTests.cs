using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>Situations in which everybody at the table would play the same card.</summary>
[TestClass]
public sealed class CommonSenseTests
{
    [TestMethod]
    // Dario comes last and has no spade. Beat, his partner, has the trick: the ten goes to him. If Anna has it, she gets nothing.
    [DataRow("spades-6", "spades-ace", "spades-7", "diamonds-10 clubs-6", "diamonds-10")]
    [DataRow("spades-ace", "spades-6", "spades-7", "diamonds-10 clubs-6", "clubs-6")]
    // He can take the trick himself, and does it with the card that brings most.
    [DataRow("spades-6", "spades-7", "spades-9", "spades-10 spades-king", "spades-10")]
    // He cannot: then the queen is a waste.
    [DataRow("spades-king", "spades-6", "spades-9", "spades-queen spades-7", "spades-7")]
    public void Pick_ForTheLastCardOfATrick_ShouldHelpTheOwnTeam(string anna, string beat, string carla, string dario, string expected)
    {
        // Arrange
        CardPlay play = Trick(GameType.Obenabe, anna, beat, carla, dario);

        // Act
        Card card = CommonSense.Pick(play);

        // Assert
        card.ShouldBe(Card.Parse(expected));
    }

    [TestMethod]
    public void Pick_ToLead_ShouldBeginWithACardThatNobodyBeats()
    {
        CardPlay play = new(
            RuleSet.House,
            GameType.Obenabe,
            Hands("clubs-king diamonds-10", "clubs-queen", "clubs-6", "diamonds-ace"),
            Anna);

        CommonSense.Pick(play).ShouldBe(Card.Parse("clubs-king"));
    }

    // Everybody but the last has played.
    private static CardPlay Trick(GameType type, params string[] hands)
    {
        CardPlay play = new(RuleSet.House, type, Hands(hands), Anna);

        foreach (string card in hands.SkipLast(1))
        {
            play.Play(Card.Parse(card));
        }

        return play;
    }

    private static List<CardSet> Hands(params string[] hands) => [.. hands.Select(Cards)];
}
