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
using SidiBarrani.Training;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>A practice partner who bids as people do: by what the hand is worth, and understood by everybody.</summary>
[TestClass]
public sealed class PlainPersonTests
{
    [TestMethod]
    public void Call_ByAnyRulesAndAfterAnything_ShouldBeAllowedAndUseOnlyWhatTheSeatSees()
    {
        CardSet[] unknown = [.. Seat.All.Select(_ => CardSet.Empty)];

        foreach (RuleSet rules in RuleSets())
        {
            for (int seed = 0; seed < 200; seed++)
            {
                // Arrange: half of the calls come from somebody who says anything, so that every situation comes up
                Random random = new(seed);
                Playout round = new(rules, default, new Seat(seed % Seat.Count), SomeDeal(seed).Hands);

                while (round.IsBidding)
                {
                    Answer[] allowed = [.. round.Allowed];

                    // Act
                    Answer call = PlainPerson.CallOf(round, allowed);
                    Answer blind = PlainPerson.CallOf(round.Assume(round.Asked, unknown), allowed);

                    // Assert
                    allowed.ShouldContain(call, $"{rules}, deal {seed}");
                    blind.ShouldBe(call, "the other hands are hidden");
                    round.Say(random.Next(2) == 0 ? call : Explorer.Any(allowed, random));
                }
            }
        }
    }

    [TestMethod]
    [DataRow("hearts-jack hearts-9 hearts-ace hearts-king hearts-queen hearts-10 hearts-8 spades-6 spades-7", GameType.Hearts)]
    [DataRow("clubs-jack clubs-9 clubs-ace clubs-king clubs-queen clubs-10 clubs-8 hearts-6 hearts-7", GameType.Clubs)]
    public void Call_WithSevenGoodTrumps_ShouldBidThatSuit(string hand, GameType type) =>
        FirstCall(hand).Bid.ShouldNotBeNull().Type.ShouldBe(type);

    [TestMethod]
    public void Call_WithAWorthlessHand_ShouldPass() =>
        FirstCall("hearts-10 hearts-8 spades-10 spades-queen spades-8 diamonds-10 diamonds-queen clubs-9 clubs-8").ShouldBe(Answer.Pass);

    [TestMethod]
    [DataRow("hearts-jack hearts-7 spades-10 spades-8 diamonds-queen diamonds-10 clubs-9 clubs-queen clubs-king", 80, "the Puur")]
    [DataRow("hearts-10 hearts-8 hearts-7 spades-ace spades-8 diamonds-queen diamonds-10 clubs-ace clubs-queen", 70, "trumps and aces")]
    [DataRow("hearts-7 spades-10 spades-8 spades-queen diamonds-queen diamonds-10 clubs-9 clubs-queen clubs-king", null, "nothing")]
    public void Call_AfterThePartnerBid60Hearts_ShouldSayWhatTheOwnHandBrings(string hand, int? points, string why)
    {
        // Carla has bid, Dario and Beat leave it to Anna
        Answer call = CallAfter(hand, opener: Carla, Bid(60), Answer.Pass, Answer.Nothing);

        call.ShouldBe(points is { } height ? Bid(height) : Answer.Pass, why);
    }

    [TestMethod]
    [DataRow("hearts-jack hearts-9 hearts-7 spades-ace spades-8 diamonds-ace diamonds-10 clubs-ace clubs-queen", true)]
    [DataRow("hearts-7 spades-10 spades-8 spades-queen diamonds-queen diamonds-10 clubs-9 clubs-queen clubs-king", false)]
    public void Call_AboutAHighBidOfTheOthers_ShouldBeSidiOnlyWithGoodCardsAgainstIt(string hand, bool isSidi)
    {
        // Dario has bid, before Anna
        Answer call = CallAfter(hand, opener: Dario, Bid(120));

        (call == Answer.Sidi).ShouldBe(isSidi);
    }

    [TestMethod]
    [DataRow("hearts-jack spades-7 spades-8 diamonds-7 diamonds-8 diamonds-9 clubs-7 clubs-8 clubs-9", GameType.Hearts, true, "the Puur")]
    [DataRow("hearts-9 hearts-6 spades-7 spades-8 diamonds-7 diamonds-8 clubs-7 clubs-8 clubs-9", GameType.Hearts, true, "guarded Näll")]
    [DataRow("hearts-9 spades-ace spades-8 diamonds-ace diamonds-8 clubs-ace clubs-7 clubs-8 clubs-9", GameType.Hearts, false, "bare Näll")]
    [DataRow("hearts-ace hearts-8 spades-ace spades-8 diamonds-7 diamonds-8 clubs-7 clubs-8 clubs-9", GameType.Obenabe, true, "two aces")]
    [DataRow("hearts-ace hearts-king spades-7 spades-8 diamonds-7 diamonds-8 clubs-7 clubs-8 clubs-9", GameType.Obenabe, false, "one suit")]
    public void Call_AboutAMatchOfTheOthers_ShouldBeSidiOnlyWithATrickTheyCannotTake(string hand, GameType type, bool isSidi, string why)
    {
        foreach (int points in new[] { RuleSet.MatchPoints, RuleSet.GeneralPoints })
        {
            // Dario has bid, before Anna, and leads
            Answer call = CallAfter(hand, opener: Dario, Bid(points, type));

            (call == Answer.Sidi).ShouldBe(isSidi, $"{why}, against {points}");
        }
    }

    [TestMethod]
    public void Call_AboutAMatchWithoutTrump_ShouldBeSidiWithASingleAceThatLeads()
    {
        const string Hand = "hearts-ace hearts-8 spades-7 spades-8 diamonds-7 diamonds-8 clubs-7 clubs-8 clubs-9";

        // Anna has passed first, so the first card is hers; Beat has bid, and Carla passed
        Answer call = CallAfter(Hand, opener: Anna, Answer.Pass, Bid(RuleSet.MatchPoints, GameType.Obenabe), Answer.Pass);

        call.ShouldBe(Answer.Sidi);
    }

    [TestMethod]
    [DataRow(General.Always, true, RuleSet.GeneralPoints)]
    [DataRow(General.None, true, RuleSet.MatchPoints)]
    [DataRow(General.None, false, CardValues.AllPoints)]
    public void Call_WithAllTricksInTheHand_ShouldBeTheHighestBidThereIs(General general, bool matchBonus, int points)
    {
        RuleSet rules = RuleSet.House with { General = general, MatchBonus = matchBonus };
        const string Hand = "spades-jack spades-9 spades-ace spades-king spades-7 spades-6 hearts-ace diamonds-ace diamonds-king";

        CallBy(rules, Hand, opener: Anna).ShouldBe(Bid(points, GameType.Spades));
    }

    [TestMethod]
    public void Call_OfDifferentPeopleWithTheSameTrumps_ShouldNotAlwaysBeTheSame()
    {
        // Arrange: what is beside the trumps is worth nothing, but makes it another person
        IEnumerable<string> people = ["spades-8", "spades-10", "spades-jack", "spades-queen", "diamonds-8", "diamonds-10", "diamonds-jack"];

        // Act
        int?[] heights = [.. people.Select(card => FirstCall(
            $"hearts-jack hearts-9 hearts-ace hearts-7 clubs-10 clubs-queen clubs-9 clubs-jack {card}").Bid?.Points)];

        // Assert
        heights.ShouldAllBe(height => height != null);
        heights.Distinct().Count().ShouldBeGreaterThan(1);
    }

    [TestMethod]
    public void PlainPlayer_ShouldBidAsAPlainPersonAndLeaveTheCardsToSomebodyElse()
    {
        PlainPlayer player = new(new PlaysTheLast());

        for (int seed = 0; seed < 20; seed++)
        {
            // Arrange: the player gets the view of its seat, the playout knows all hands
            GameState game = GameState.Start(RuleSet.House, SomeDeal(seed), Anna);
            Playout round = new(RuleSet.House, default, Anna, SomeDeal(seed).Hands);

            while (!game.Round.IsOver)
            {
                // Act
                GameView view = GameView.Of(game, game.Round.Asked);
                Answer answer = player.Decide(view);

                // Assert
                answer.ShouldBe(round.IsBidding ? PlainPerson.CallOf(round, [.. round.Allowed]) : view.Allowed[^1], $"deal {seed}");
                round.Say(answer);
                game = game.With(view.Seat, answer);
            }
        }
    }

    private static Answer FirstCall(string hand) => CallBy(RuleSet.House, hand, opener: Anna);

    private static Answer CallAfter(string hand, Seat opener, params Answer[] before) => CallBy(RuleSet.House, hand, opener, before);

    // What Anna says with this hand.
    private static Answer CallBy(RuleSet rules, string hand, Seat opener, params Answer[] before)
    {
        Playout round = new(rules, default, opener, [Cards(hand), CardSet.Empty, CardSet.Empty, CardSet.Empty]);
        Array.ForEach(before, round.Say);
        round.Asked.ShouldBe(Anna);

        return PlainPerson.CallOf(round, [.. round.Allowed]);
    }

    private sealed class PlaysTheLast : IPlayer
    {
        public Answer Decide(GameView view) => view.Allowed[^1];
    }
}
