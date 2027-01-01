using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

[TestClass]
public sealed class HiddenHandsTests
{
    private const int Guesses = 20_000;

    [TestMethod]
    [DataRow(GameType.Hearts)]
    [DataRow(GameType.Obenabe)]
    public void Guess_InAnySituation_ShouldDealTheHiddenCardsAndBeAbleToHitTheTruth(GameType type)
    {
        // Arrange
        Random random = new(2);
        GameState game = AfterBidding(type);

        while (!game.Round.IsOver)
        {
            GameView view = GameView.Of(game, game.Round.Asked);
            Seat[] others = [.. Seat.All.Where(seat => seat != view.Seat)];

            // Act: the cards are weighted so that only the true hands are left
            CardSet[] hands = HiddenFrom(view, (_, _) => 1).Guess(random);
            CardSet[] truth = HiddenFrom(view, (card, seat) => game.Round.HandOf(seat).Contains(card) ? 1 : 0).Guess(random);

            // Assert
            hands[view.Seat.Number].IsEmpty.ShouldBeTrue();
            others.ShouldAllBe(seat => hands[seat.Number].Count == game.Round.HandOf(seat).Count);
            Union(hands).ShouldBe(Union(others.Select(game.Round.HandOf)));
            others.ShouldAllBe(seat => truth[seat.Number] == game.Round.HandOf(seat));
            game = game.WithAnyAnswer(random);
        }
    }

    [TestMethod]
    [DataRow(GameType.Obenabe, false)]
    [DataRow(GameType.Hearts, true)]
    public void Guess_AfterSomebodyDidNotFollow_ShouldNotGiveThemTheSuit(GameType type, bool mayHoldThePuur)
    {
        // Arrange: Anna leads a heart, and Beat discards
        GameState game = AfterBidding(type, seed => HasNo(seed, Beat, Suit.Hearts) && !HasNo(seed, Anna, Suit.Hearts));
        game = game.With(Anna, Answer.Play(game.Round.HandOf(Anna).OfSuit(Suit.Hearts).First));
        game = game.With(Beat, game.Round.AllowedFor(Beat)[0]);
        HiddenHands hidden = HiddenFrom(GameView.Of(game, Carla), (_, _) => 1);
        Random random = new(3);

        // Act
        CardSet hearts = Union(Enumerable.Range(0, 500).Select(_ => hidden.Guess(random)[Beat.Number].OfSuit(Suit.Hearts)));

        // Assert: nobody has to give away the jack of trump
        hearts.ShouldBe(mayHoldThePuur && !game.Round.HandOf(Carla).Contains(Puur) ? CardSet.Empty.With(Puur) : CardSet.Empty);
    }

    [TestMethod]
    public void Guess_WithACardThreeTimesAsLikelyForOneSeat_ShouldGiveItThereThreeTimesAsOften()
    {
        // Arrange: nothing is played yet, and all cards are alike but one
        GameState game = AfterBidding(GameType.Obenabe);
        Card card = game.Round.HandOf(Carla).First;
        HiddenHands hidden = HiddenFrom(GameView.Of(game, Anna), (other, seat) => other == card && seat == Beat ? 3 : 1);
        Random random = new(5);

        // Act
        int withBeat = Enumerable.Range(0, Guesses).Count(_ => hidden.Guess(random)[Beat.Number].Contains(card));

        // Assert: 3 of 3 + 1 + 1
        ((double)withBeat / Guesses).ShouldBe(0.6, 0.02);
    }

    [TestMethod]
    [DataRow(Undertrumping.OnlyWithNothingElse, true, true)]
    [DataRow(Undertrumping.WithoutLedSuit, true, false)]
    [DataRow(Undertrumping.Always, false, false)]
    public void ATrumpBelowAnotherOne_ShouldTellWhatItsPlayerDoesNotHold(Undertrumping rule, bool noSpade, bool noDiamond)
    {
        // Arrange: hearts are trumps. Anna leads a spade, Beat trumps with the nine, and Carla plays the six below it.
        RuleSet rules = RuleSet.House with { Undertrumping = rule };
        RememberedPlay tricks = new(new CardPlay(rules, GameType.Hearts, SomeDeal().Hands, Anna));

        // Act
        foreach (string card in new[] { "spades-ace", "hearts-9", "hearts-6" })
        {
            tricks.Add(Card.Parse(card));
        }

        // Assert
        tricks.MissingAt(Carla).Contains(Card.Parse("spades-7")).ShouldBe(noSpade);
        tricks.MissingAt(Carla).Contains(Card.Parse("diamonds-7")).ShouldBe(noDiamond);
        tricks.MissingAt(Carla).Contains(Card.Parse("hearts-7")).ShouldBeFalse();
        tricks.MissingAt(Beat).IsEmpty.ShouldBeTrue("a trump on a spade is always allowed");
    }

    private static HiddenHands HiddenFrom(GameView view, Func<Card, Seat, double> weightOf) =>
        new(view.Seat, CardSet.Of(view.Hand), Playout.Of(view, []).Tricks, weightOf);

    private static Card Puur => Card.Of(Suit.Hearts, Rank.Jack);

    private static bool HasNo(int seed, Seat seat, Suit suit) => SomeDeal(seed).Hands[seat.Number].OfSuit(suit).Without(Puur).IsEmpty;

    private static CardSet Union(IEnumerable<CardSet> hands) => hands.Aggregate(CardSet.Empty, (all, hand) => all.Union(hand));
}
