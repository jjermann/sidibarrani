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
using SidiBarrani.Players.Networks;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>A playout has to be the real round, only faster, and a seat must not see more of it than of the real one.</summary>
[TestClass]
public sealed class PlayoutTests
{
    [TestMethod]
    [DynamicData(nameof(RuleSets))]
    public void Playout_InAnyBidding_ShouldAskTheSameAndShowEachSeatWhatItSeesInTheRealRound(RuleSet rules)
    {
        Sight sight = new();
        Sight inReality = new();

        for (int seed = 0; seed < 20; seed++)
        {
            // Arrange: the playout knows all hands, a view only those of its seat
            Random random = new(seed);
            TeamPoints score = new(20, 30);
            GameState game = GameState.Start(rules, SomeDeal(seed), Beat, score);
            Playout playout = new(rules, score, Beat, SomeDeal(seed).Hands);

            while (!playout.Bidding.IsOver)
            {
                // Act
                Seat asked = playout.Bidding.Asked;
                Playout seen = Playout.Of(GameView.Of(game, asked));
                sight.Look(playout, asked);
                inReality.Look(seen, asked);

                // Assert
                asked.ShouldBe(game.Round.Asked);
                playout.Bidding.Allowed().ShouldBe(game.Round.AllowedFor(asked));
                seen.Bidding.Allowed().ShouldBe(game.Round.AllowedFor(asked));
                sight.Packed().ShouldBe(inReality.Packed());
                Answer[] allowed = [.. playout.Bidding.Allowed()];
                Answer call = allowed[random.Next(3) == 0 ? random.Next(Math.Min(allowed.Length, 12)) : 0];
                playout.Say(call);
                game = game.With(asked, call);
            }

            playout.HasContract.ShouldBe(!game.Round.IsOver);
        }
    }

    [TestMethod]
    [DataRow(GameType.Clubs)]
    [DataRow(GameType.Undenufe)]
    public void Sight_OfTheSameBiddingFurtherAroundTheTableWithOtherSuits_ShouldBeTheSame(GameType type)
    {
        // Arrange: every seat one further, every suit another one
        IReadOnlyList<CardSet> hands = SomeDeal().Hands;
        Playout round = new(RuleSet.House, default, Anna, hands);
        Playout turned = new(RuleSet.House, default, Beat, [.. Seat.All.Select(seat => Exchanged(hands[seat.Previous.Number]))]);
        Sight sight = new();
        Sight same = new();
        round.Say(Bid(60, type));
        turned.Say(Bid(60, Exchanged(type)));

        // Act
        sight.Look(round, Beat);
        same.Look(turned, Carla);

        // Assert
        for (int suit = 0; suit < 4; suit++)
        {
            same[(int)Exchanged((GameType)suit)].ToArray().ShouldBe(sight[suit].ToArray(), ignoreOrder: true);
        }

        same[4].ToArray().ShouldBe(sight[4].ToArray());
    }

    [TestMethod]
    public void Sight_ShouldTellSituationsApartThatCallForDifferentAnswers()
    {
        // Arrange
        Playout[] rounds =
        [
            After(RuleSet.House, default, Answer.Pass),
            After(RuleSet.House, default, Bid(50)),
            After(RuleSet.House, default, Bid(60)),
            After(RuleSet.House, default, Bid(50, GameType.Obenabe)),
            After(RuleSet.House, default, Bid(RuleSet.MatchPoints)),
            After(RuleSet.House, default, Bid(RuleSet.GeneralPoints)),
            After(RuleSet.Published, default, Bid(50)),
            After(RuleSet.House, new TeamPoints(190, 0), Bid(50)),
            After(RuleSet.House, new TeamPoints(0, 190), Bid(50)),
            After(RuleSet.House, default, Bid(50), Answer.Sidi),
            After(RuleSet.House, default, Bid(50), Answer.Pass),
        ];
        Sight sight = new();

        // Act
        string[] sights = [.. rounds.Select(round =>
        {
            sight.Look(round, Beat);

            return string.Join(' ', sight.Packed());
        })];

        // Assert
        sights.ShouldBeUnique();

        static Playout After(RuleSet rules, TeamPoints score, params Answer[] calls)
        {
            Playout round = new(rules, score, Anna, SomeDeal().Hands);
            Array.ForEach(calls, round.Say);

            return round;
        }
    }

    [TestMethod]
    public void Assume_InTheMiddleOfTheTricks_ShouldLeadBackToTheRealSituation()
    {
        // Arrange
        Random random = new(4);
        GameState game = AfterBidding(GameType.Hearts);

        while (!game.Round.IsOver)
        {
            GameView view = GameView.Of(game, game.Round.Asked);

            // Act
            Playout known = Playout.Of(view);
            CardPlay play = known.Assume(view.Seat, [.. Seat.All.Select(game.Round.HandOf)]).Play;

            // Assert
            Seat.All.ShouldAllBe(seat => play.HandOf(seat) == game.Round.HandOf(seat));
            play.Turn.ShouldBe(view.Seat);
            play.Points.ShouldBe(game.Round.Play.Points);
            play.Allowed().ToList().Select(Answer.Play).ShouldBe(view.Allowed);
            Seat.All.Where(seat => seat != view.Seat).ShouldAllBe(seat => known.Play.HandOf(seat).IsEmpty);
            game = game.WithAnyAnswer(random);
        }
    }

    private static CardSet Exchanged(CardSet cards) =>
        CardSet.Of(cards.ToList().Select(card => Card.Of((Suit)Exchanged((GameType)card.Suit), card.Rank)));

    private static GameType Exchanged(GameType type) => type.HasTrump ? (GameType)(((int)type + 1) % 4) : type;

    private static IEnumerable<RuleSet> RuleSets() => Examples.RuleSets();
}
