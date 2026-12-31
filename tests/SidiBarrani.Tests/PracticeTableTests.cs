using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Training;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>A finished deal is turned around the table and its suits are exchanged: what came of it has to turn along.</summary>
[TestClass]
public sealed class PracticeTableTests
{
    private const int EveryTurnAndExchange = 500;

    [TestMethod]
    public void Difference_OfATurnedDeal_ShouldFitTheHandsOnTheTable()
    {
        // Arrange: made-up outcomes that can be read off the hands. The leader's team makes ten points for every trump the leader holds.
        FinishedDeals deals = DealsWhere((trumps, leader) => new Outcome(TeamPoints.For(leader.Team, 10 * trumps, CardValues.AllPoints - (10 * trumps)), 0b1111));

        for (int i = 0; i < EveryTurnAndExchange; i++)
        {
            PracticeTable table = PlayedFor60(new PracticeTable(deals, RuleSet.House, new Random(i)));
            Round round = table.Game.Round;
            int trumps = round.Deal.Hands[round.Opener.Number].OfSuit((Suit)round.Bidding.Highest!.Value.Type).Count;

            // Act
            float difference = table.Difference();

            // Assert: the opener has bid, and leads
            float expected = 10 * trumps >= 60 ? trumps + 6 - Scoring.Written(RuleSet.House, 157 - (10 * trumps)) : -(Scoring.Written(RuleSet.House, 157 - (10 * trumps)) + 6);
            difference.ShouldBe(round.Opener.Team == Team.First ? expected : -expected);
        }
    }

    [TestMethod]
    public void Difference_WhenOneTeamHasAllTricks_ShouldCountTheMatchForTheRightOne()
    {
        // Arrange: the leader's team takes every trick, both partners at least one
        FinishedDeals deals = DealsWhere((_, leader) => new Outcome(TeamPoints.For(leader.Team, CardValues.AllPoints, 0), (1 << leader.Number) | (1 << leader.Partner.Number)));

        for (int i = 0; i < EveryTurnAndExchange; i++)
        {
            PracticeTable table = PlayedFor60(new PracticeTable(deals, RuleSet.House, new Random(i)));

            // Act and assert: 26 tens for the Match and 6 for the bid
            table.Difference().ShouldBe(table.Game.Round.Opener.Team == Team.First ? 32 : -32);
        }
    }

    private static PracticeTable PlayedFor60(PracticeTable table)
    {
        table.Say(Bid(60, (GameType)(table.Asked.Number % 4)));

        while (!table.IsOver)
        {
            table.Say(table.View.Allowed.Contains(Answer.Pass) ? Answer.Pass : Answer.Nothing);
        }

        return table;
    }

    // One deal in the form in which finished deals are stored: who holds each card, then points and winners for each game type and leader.
    private static FinishedDeals DealsWhere(Func<int, Seat, Outcome> outcomeOf)
    {
        Deal deal = SomeDeal();
        IEnumerable<byte> owners = Enumerable.Range(0, Card.Count).Select(card => (byte)Seat.All.Single(seat => deal.Hands[seat.Number].Contains(new Card(card))).Number);
        IEnumerable<byte> outcomes =
            from type in GameTypes.All
            from leader in Seat.All
            let outcome = outcomeOf(type.HasTrump ? deal.Hands[leader.Number].OfSuit((Suit)type).Count : 0, leader)
            from number in new[] { (byte)outcome.Points.First, (byte)outcome.Winners }
            select number;
        string file = Path.GetTempFileName();
        File.WriteAllBytes(file, [.. owners, .. outcomes]);
        FinishedDeals deals = FinishedDeals.Read(file);
        File.Delete(file);

        return deals;
    }
}
