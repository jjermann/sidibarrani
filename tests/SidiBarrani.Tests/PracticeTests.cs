using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Training;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>What the learner remembers has to be what really comes of its calls, seen from the right side of the table.</summary>
[TestClass]
public sealed class PracticeTests
{
    [TestMethod]
    public void Memory_OfAQuestion_ShouldTellWhatBothCallsBroughtOnTheSameDeal()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            // Arrange: Beat learns. He passes on a bid of 60, and wants to know what a Sidi would have brought.
            PracticeRound round = Round(seed);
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
            memory.GainOfFirst.ShouldBe(GainFor(round, Doubling.None));
            memory.GainOfSecond.ShouldBe(GainFor(round, Doubling.Sidi));
            Seat.All.Where(seat => seat != Beat).ShouldAllBe(seat =>
                SomeDeal(seed).Hands[seat.Number].ToList().All(card => memory.Holders[card.Number] == seat.StepsAfter(Beat)));
        }
    }

    [TestMethod]
    public void Settle_AtTheEndOfABidding_ShouldLetTheLearnerReadTheHands()
    {
        // Arrange
        PracticeRound round = Round(seed: 1);
        round.Round.Say(Bid(60));
        ToTheEnd(round);

        // Act
        IReadOnlyList<Memory> memories = round.Settle();

        // Assert
        Memory reading = memories.ShouldHaveSingleItem();
        reading.Seat.ShouldBe(Beat);
        reading.First.ShouldBeNull();
        reading.Holders.Count(holder => holder > 0).ShouldBe(27);
    }

    private static PracticeRound Round(int seed)
    {
        PracticeDeal deal = new(SomeDeal(seed).Hands);

        return new PracticeRound(new Playout(RuleSet.House, default, Anna, deal.Hands), deal, [0, PracticeRound.Learner, 0, 0], []) { IsMain = true };
    }

    private static void ToTheEnd(PracticeRound round)
    {
        while (round.GoOn())
        {
            round.Round.Say(round.Allowed[0]);
        }
    }

    // What the round brings Beat's team when Anna plays for 60 in hearts.
    private static float GainFor(PracticeRound round, Doubling doubled)
    {
        Outcome end = new Foresight(exactTricks: 5).EndOf(round.Round.Play);

        return WinChance.GainOf(RuleSet.House, default, Scoring.Of(RuleSet.House, new Bid(60, GameType.Hearts), Anna, doubled, end), Team.Second);
    }
}
