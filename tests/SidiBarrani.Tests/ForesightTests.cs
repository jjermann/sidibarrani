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

/// <summary>Ends that can be worked out by hand.</summary>
[TestClass]
public sealed class ForesightTests
{
    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    public void EndOf_WhenOneSeatHasAllTrumps_ShouldBeItsGeneral(int number)
    {
        // Arrange: hearts for one, a suit each for the others
        Seat seat = new(number);
        CardPlay play = new(
            RuleSet.House,
            GameType.Hearts,
            [.. Seat.All.Select(other => CardSet.AllOf((Suit)other.StepsAfter(seat)))],
            seat);

        // Act
        Outcome end = new Foresight().EndOf(play);

        // Assert
        end.ShouldBe(new Outcome(TeamPoints.For(seat.Team, CardValues.AllPoints, 0), 1 << number));
    }

    [TestMethod]
    public void EndOf_AnEndingOfTwoTricks_ShouldCountWhatTheBestPlayBrings()
    {
        // Arrange: Anna has taken seven tricks. Of the last two one goes to Dario, whatever she leads.
        CardPlay play = Ending(Anna, "spades-ace clubs-6", "diamonds-10 spades-8", "spades-king diamonds-7", "clubs-ace spades-6");

        // Act
        Outcome end = new Foresight().EndOf(play);

        // Assert: she gives him the first one, with the ten of Beat, and takes the last: ace, eight and king, 11 + 8 + 4, and five for the
        // last trick. The other way round it would be five less.
        end.Points.First.ShouldBe(play.Points.First + 28);
        end.Points.Second.ShouldBe(CardValues.AllPoints - end.Points.First);
        end.Winners.ShouldBe(0b1111, "no Match, so it does not matter who has taken which trick");
    }

    [TestMethod]
    [DataRow("spades-ace clubs-ace", "diamonds-10 diamonds-8", 0b0001, "Anna has two aces and leads")]
    [DataRow("spades-ace clubs-6", "clubs-king diamonds-8", 0b0001, "Carla throws her king away in time")]
    [DataRow("spades-ace clubs-6", "clubs-king clubs-7", 0b0101, "Carla cannot get rid of both and has to take the last one")]
    public void EndOf_WhenOneSeatHasTakenEverythingSoFar_ShouldBeItsGeneralOnlyIfItCanTakeTheRest(
        string anna,
        string carla,
        int winners,
        string why)
    {
        // Arrange: the others cannot take a trick any more
        CardPlay play = Ending(Anna, anna, "hearts-7 diamonds-6", carla, "hearts-6 diamonds-7");

        // Act
        Outcome end = new Foresight().EndOf(play);

        // Assert
        end.Points.First.ShouldBe(CardValues.AllPoints);
        end.Winners.ShouldBe(winners, why);
    }

    // Everybody has the given cards left. The tricks before have all been taken by one seat, with trumps that the others did not have.
    private static CardPlay Ending(Seat taker, params string[] left)
    {
        CardSet[] ends = [.. left.Select(Cards)];
        CardSet gone = CardSet.Full.Except(ends.Aggregate(CardSet.Empty, (all, hand) => all.Union(hand)));
        List<Card> strong = [.. gone.ToList().OrderByDescending(card => CardValues.Strength(GameType.Obenabe, card))];
        CardPlay play = new(RuleSet.House, GameType.Obenabe, ends, taker);

        // The hands do not have to hold these cards: what is played is played.
        while (strong.Count > 0)
        {
            Card lead = strong[0];
            strong.RemoveAt(0);
            play.Play(lead);

            for (int i = 1; i < Seat.Count; i++)
            {
                Card weakest = strong[^1];
                strong.RemoveAt(strong.Count - 1);
                play.Play(weakest);
            }
        }

        return play;
    }
}
