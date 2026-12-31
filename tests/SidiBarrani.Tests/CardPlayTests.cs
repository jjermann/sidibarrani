using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Tests;

[TestClass]
public sealed class CardPlayTests
{
    [TestMethod]
    // Another suit was led and trumped with the ace: a lower trump is not allowed while something else is left …
    [DataRow("spades-ace", "hearts-ace", "hearts-6 clubs-7", Undertrumping.OnlyWithNothingElse, "clubs-7")]
    [DataRow("spades-ace", "hearts-ace", "hearts-6 clubs-7", Undertrumping.WithoutLedSuit, "hearts-6 clubs-7")]
    // … but with nothing but trumps every trump is, also when a higher one is in the hand.
    [DataRow("spades-ace", "hearts-ace", "hearts-6 hearts-9", Undertrumping.OnlyWithNothingElse, "hearts-6 hearts-9")]
    // A trump is always allowed instead of following suit.
    [DataRow("spades-ace", "spades-6", "spades-7 hearts-6 clubs-7", Undertrumping.OnlyWithNothingElse, "hearts-6 spades-7")]
    // When trump is led nobody has to give away the Puur.
    [DataRow("hearts-6", "hearts-7", "hearts-jack clubs-7", Undertrumping.OnlyWithNothingElse, "hearts-jack clubs-7")]
    [DataRow("hearts-6", "hearts-7", "hearts-jack hearts-8 clubs-7", Undertrumping.OnlyWithNothingElse, "hearts-8 hearts-jack")]
    public void Allowed_WithHeartsAsTrump_ShouldFollowTheRules(string first, string second, string hand, Undertrumping undertrumping, string expected)
    {
        // Arrange
        CardSet third = Cards(hand);
        CardPlay play = new(
            RuleSet.House with { Undertrumping = undertrumping },
            GameType.Hearts,
            [Cards(first), Cards(second), third, CardSet.Empty],
            new Seat(0));

        // Act
        play.Play(Card.Parse(first));
        play.Play(Card.Parse(second));

        // Assert
        play.Allowed().ShouldBe(Cards(expected));
    }

    private static CardSet Cards(string codes) => CardSet.Of(codes.Split(' ').Select(Card.Parse));
}
