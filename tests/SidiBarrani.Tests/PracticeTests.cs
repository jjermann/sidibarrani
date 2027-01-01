using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Players.Networks;
using SidiBarrani.Training;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>What the learner remembers has to be what really comes of its calls, seen from the right side of the table.</summary>
[TestClass]
public sealed class PracticeTests
{
    [TestMethod]
    [DataRow(0, -1, "Anna has all hearts and takes everything")]
    [DataRow(1, 1, "Beat has them, and she takes nothing")]
    public void Memory_OfAQuestion_ShouldTellWhatBothCallsBroughtOnTheSameDeal(int withAllHearts, int sign, string why)
    {
        // Arrange: Beat learns. He passes on 60 hearts of Anna, and wants to know what a Sidi would have brought.
        PracticeRound round = Round(withAllHearts);
        round.Round.Say(Bid(60));
        round.GoOn().ShouldBeTrue();

        // Act
        PracticeRound branch = round.Branch(Answer.Pass, Answer.Sidi);
        round.Round.Say(Answer.Pass);
        ToTheEnd(branch);
        ToTheEnd(round);
        branch.Settle().ShouldBeEmpty("only one of the two outcomes is known");
        Memory memory = round.Settle().Single(memory => memory.First is not null);

        // Assert: the same tricks, once doubled
        (memory.GainOfFirst * sign).ShouldBeGreaterThan(0, why);
        (memory.GainOfSecond / memory.GainOfFirst).ShouldBe(2, 0.5);
    }

    [TestMethod]
    public void Settle_AtTheEndOfABidding_ShouldLetTheLearnerReadTheHands()
    {
        // Arrange: hearts for Anna, spades for Beat, diamonds for Carla, clubs for Dario
        PracticeRound round = Round(withAllHearts: 0);
        round.Round.Say(Bid(60));
        ToTheEnd(round);

        // Act
        IReadOnlyList<Memory> memories = round.Settle();

        // Assert: Carla sits one step after Beat, Dario two, Anna three
        Memory reading = memories.ShouldHaveSingleItem();
        reading.Seat.ShouldBe(Beat);
        reading.First.ShouldBeNull();
        reading.Holders.Chunk(Card.RanksPerSuit).Select(suit => suit.Distinct().Single()).ShouldBe(new byte[] { 3, 0, 1, 2 });
    }

    [TestMethod]
    public void Step_ShouldLetEverybodyMakeTheCallTheyExpectMostOf()
    {
        // Arrange: everybody likes 60 hearts best, and then to pass
        PracticeHall hall = new(tables: 6, _ => (RuleSet.House, default, [0, 0, 0, 0]), isLearning: false);

        // Act
        while (hall.Finished.Count < 6)
        {
            hall.Step((_, sights) => [.. sights.SelectMany(_ => Expecting((Bid(60), 2), (Answer.Pass, 1)))], curiosity: 0);
        }

        // Assert
        hall.Finished.ShouldAllBe(round =>
            round.Result()!.Bid == new Bid(60, GameType.Hearts) && round.Result()!.BidBy == round.Round.Opener);
    }

    [TestMethod]
    public void Step_WhileLearning_ShouldRememberTheBestCallAndAnotherOne()
    {
        // Arrange
        int[] onlyLearners = [PracticeRound.Learner, PracticeRound.Learner, PracticeRound.Learner, PracticeRound.Learner];
        PracticeHall hall = new(tables: 6, _ => (RuleSet.House, default, onlyLearners), isLearning: true);
        List<Memory> memories = [];

        // Act: everybody likes to pass best, so every bidding ends without a bid, and the other calls are followed a little longer
        for (int i = 0; i < 20; i++)
        {
            memories.AddRange(hall.Step((_, sights) => [.. sights.SelectMany(_ => Expecting((Answer.Pass, 1)))], curiosity: 0));
        }

        // Assert
        hall.Finished.ShouldAllBe(round => round.Result() == null);
        memories.ShouldNotBeEmpty();
        memories.ShouldAllBe(memory => memory.First == Answer.Pass && memory.Second != Answer.Pass && memory.GainOfFirst == 0);
    }

    // Nothing is expected of all other calls.
    private static float[] Expecting(params (Answer Call, float Value)[] favourites)
    {
        float[] values = new float[Network.Calls];
        Array.ForEach(favourites, favourite => values[favourite.Call.Number - Card.Count] = favourite.Value);

        return values;
    }

    // Everybody has a whole suit. Beat learns, the others are a partner of his.
    private static PracticeRound Round(int withAllHearts)
    {
        PracticeDeal deal = new([.. Seat.All.Select(seat => CardSet.AllOf((Suit)seat.StepsAfter(new Seat(withAllHearts))))]);

        return new PracticeRound(new Playout(RuleSet.House, default, Anna, deal.Hands), deal, [0, PracticeRound.Learner, 0, 0], [])
        { IsMain = true };
    }

    private static void ToTheEnd(PracticeRound round)
    {
        while (round.GoOn())
        {
            round.Round.Say(round.Allowed[0]);
        }
    }
}
