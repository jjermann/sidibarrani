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
            Playout playout = new(rules, score, Beat, SomeDeal(seed).Hands, strangers: [Dario]);

            while (!playout.Bidding.IsOver)
            {
                // Act
                Seat asked = playout.Bidding.Asked;
                Playout seen = Playout.Of(GameView.Of(game, asked), strangers: [Dario]);
                sight.Look(playout);
                inReality.Look(seen);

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
        sight.Look(round);
        same.Look(turned);

        // Assert
        for (int suit = 0; suit < 4; suit++)
        {
            same[(int)Exchanged((GameType)suit)].ToArray().ShouldBe(sight[suit].ToArray(), ignoreOrder: true);
        }

        same[4].ToArray().ShouldBe(sight[4].ToArray());
    }

    [TestMethod]
    [DynamicData(nameof(RuleSets))]
    public void Sight_OfTheTricks_ShouldBeWhatTheSeatSeesInTheRealRound(RuleSet rules)
    {
        Sight sight = new();
        Sight inReality = new();

        for (int seed = 0; seed < 20; seed++)
        {
            // Arrange: the playout knows all hands, a view only those of its seat
            Random random = new(seed);
            GameState game = GameState.Start(rules, SomeDeal(seed), Beat);
            Playout playout = new(rules, default, Beat, SomeDeal(seed).Hands, strangers: [Dario]);

            while (!playout.Bidding.IsOver)
            {
                Seat asked = playout.Bidding.Asked;
                Answer[] allowed = [.. playout.Bidding.Allowed()];
                Answer call = allowed[random.Next(3) == 0 ? random.Next(Math.Min(allowed.Length, 12)) : 0];
                playout.Say(call);
                game = game.With(asked, call);
            }

            while (!playout.IsOver)
            {
                // Act
                Playout seen = Playout.Of(GameView.Of(game, game.Round.Asked), strangers: [Dario]);
                sight.Look(playout);
                inReality.Look(seen);

                // Assert
                playout.Asked.ShouldBe(game.Round.Asked);
                sight.Packed().ShouldBe(inReality.Packed());
                Answer card = Answer.Play(playout.Cards.At(random.Next(playout.Cards.Count)));
                playout.Say(card);
                game = game.With(game.Round.Asked, card);
            }
        }
    }

    [TestMethod]
    [DataRow(GameType.Clubs)]
    [DataRow(GameType.Obenabe)]
    public void Sight_OfTheSameTricksFurtherAroundTheTableWithOtherSuits_ShouldBeTheSame(GameType type)
    {
        // Arrange: every seat one further, every suit another one
        Random random = new(7);
        IReadOnlyList<CardSet> hands = SomeDeal().Hands;
        Playout round = Bid60(Anna, type, hands);
        Playout turned = Bid60(Beat, Exchanged(type), [.. Seat.All.Select(seat => Exchanged(hands[seat.Previous.Number]))]);
        Sight sight = new();
        Sight ofSame = new();

        while (!round.IsOver)
        {
            // Act
            sight.Look(round);
            ofSame.Look(turned);

            // Assert
            for (int suit = 0; suit < 4; suit++)
            {
                ofSame[(int)Exchanged((GameType)suit)].ToArray().ShouldBe(sight[suit].ToArray(), ignoreOrder: true);
            }

            ofSame[4].ToArray().ShouldBe(sight[4].ToArray(), ignoreOrder: true);
            Card card = round.Cards.At(random.Next(round.Cards.Count));
            round.Say(Answer.Play(card));
            turned.Say(Answer.Play(Exchanged(CardSet.Empty.With(card)).First));
        }

        static Playout Bid60(Seat seat, GameType played, IReadOnlyList<CardSet> dealt)
        {
            Playout bid = new(RuleSet.House, default, seat, dealt);
            bid.Say(Bid(60, played));

            while (!bid.Bidding.IsOver)
            {
                bid.Say(bid.Bidding.Allowed().First());
            }

            return bid;
        }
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
            After(RuleSet.House with { LowestBid = 50 }, default, Bid(50)),
            After(RuleSet.House with { LowestBid = 60 }, default, Bid(60)),
            After(RuleSet.House, new TeamPoints(190, 0), Bid(50)),
            After(RuleSet.House, new TeamPoints(0, 190), Bid(50)),
            After(RuleSet.House, default, Bid(50), Answer.Sidi),
            After(RuleSet.House, default, Bid(50), Answer.Pass),
        ];
        Sight sight = new();

        // Act
        string[] sights = [.. rounds.Select(round =>
        {
            sight.Look(round);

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
    public void Sight_WithAStrangerAtTheTable_ShouldTellWhereTheySitAndNothingElse()
    {
        // Arrange: the same round, once among those who have agreements with each other, and three times Carla has none
        Random random = new(3);
        Playout known = new(RuleSet.House, default, Anna, SomeDeal().Hands);
        Playout[] withStranger =
            [.. Enumerable.Range(0, 3).Select(_ => new Playout(RuleSet.House, default, Anna, SomeDeal().Hands, strangers: [Carla]))];
        Sight sight = new();
        Sight ofStranger = new();
        HashSet<int> seats = [];

        while (!known.IsOver)
        {
            // Act: one goes on as it is, one as a copy, and one as with guessed hands, which are the right ones here
            CardSet[] hands = [.. Seat.All.Select(known.HandOf)];
            withStranger = [withStranger[0], withStranger[1].Copy(), withStranger[2].Assume(known.Asked, hands)];
            sight.Look(known);

            // Assert: for Carla all three others are strangers
            int[] strangers = known.Asked == Carla ? [1, 2, 3] : [Carla.StepsAfter(known.Asked)];
            seats.UnionWith(strangers);
            short[] marks = [.. strangers.Select(steps => (short)(Sight.Strangers + steps - 1))];
            Answer[] allowed = [.. known.Allowed];
            Answer answer = allowed[random.Next(Math.Min(allowed.Length, 3))];

            foreach (Playout round in withStranger)
            {
                ofStranger.Look(round);
                ofStranger[4].ToArray().Except(sight[4].ToArray()).ShouldBe(marks);
                sight[4].ToArray().Except(ofStranger[4].ToArray()).ShouldBeEmpty();

                for (int suit = 0; suit < 4; suit++)
                {
                    ofStranger[suit].ToArray().ShouldBe(sight[suit].ToArray());
                }

                round.Say(answer);
            }

            known.Say(answer);
        }

        seats.Count.ShouldBe(3, "she was the next one, the partner and the previous one");
    }

    [TestMethod]
    public void Sight_AfterTheLongestBiddingThereIs_ShouldHaveRoomForEveryMark()
    {
        // Arrange: as much as possible differs from the house rules, and everybody raises Undenufe by the smallest step
        RuleSet rules = RuleSet.Published with
        {
            BidStep = 5,
            General = General.WhenBid,
            SidiChance = SidiChance.InTurn,
            Undertrumping = Undertrumping.Always,
            AfterPassing = AfterPassing.OutForThisRound,
        };
        Playout round = new(rules, default, Anna, SomeDeal().Hands, strangers: [Anna, Beat, Carla, Dario]);
        Sight sight = new();

        while (!round.IsOver)
        {
            // Act
            sight.Look(round);

            // Assert
            sight[4].Length.ShouldBeLessThanOrEqualTo(Sight.MostMarks);
            round.Say(round.Allowed.FirstOrDefault(answer => answer.Bid?.Type == GameType.Undenufe, round.Allowed.Last()));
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
            Playout known = Playout.Of(view, strangers: []);
            CardPlay play = known.Assume(view.Seat, [.. Seat.All.Select(game.Round.HandOf)]).Tricks.Play;

            // Assert
            Seat.All.ShouldAllBe(seat => play.HandOf(seat) == game.Round.HandOf(seat));
            play.Turn.ShouldBe(view.Seat);
            play.Points.ShouldBe(game.Round.Play.Points);
            play.Allowed().ToList().Select(Answer.Play).ShouldBe(view.Allowed);
            Seat.All.Where(seat => seat != view.Seat).ShouldAllBe(seat => known.HandOf(seat).IsEmpty);
            game = game.WithAnyAnswer(random);
        }
    }

    [TestMethod]
    public void Assume_DuringTheBidding_ShouldGiveEverybodyTheGuessedHand()
    {
        // Arrange: Beat knows only his own hand
        GameState game = GameState.Start(RuleSet.House, SomeDeal(), Anna).With(Anna, Bid(50));
        IReadOnlyList<CardSet> guess = SomeDeal(2).Hands;

        // Act
        Playout assumed = Playout.Of(GameView.Of(game, Beat), strangers: []).Assume(Beat, guess);

        // Assert
        assumed.HandOf(Beat).ShouldBe(SomeDeal().Hands[Beat.Number]);
        new[] { Anna, Carla, Dario }.ShouldAllBe(seat => assumed.HandOf(seat) == guess[seat.Number]);
    }

    [TestMethod]
    [DataRow(0, 0)]
    [DataRow(190, 0)]
    [DataRow(40, 195)]
    public void GainOf_ShouldCountFromTheScoreOfTheGame(int first, int second)
    {
        // Arrange
        TeamPoints score = new(first, second);
        Playout round = new(RuleSet.House, score, Anna, SomeDeal().Hands);

        // Act
        while (!round.IsOver)
        {
            round.Say(round.Calls.Count == 0 ? Bid(60) : round.Allowed.First());
        }

        // Assert
        round.GainOf(Team.First).ShouldBe(WinChance.GainOf(RuleSet.House, score, round.Result.ShouldNotBeNull(), Team.First));
    }

    private static CardSet Exchanged(CardSet cards) =>
        CardSet.Of(cards.ToList().Select(card => Card.Of((Suit)Exchanged((GameType)card.Suit), card.Rank)));

    private static GameType Exchanged(GameType type) => type.HasTrump ? (GameType)(((int)type + 1) % 4) : type;

    private static IEnumerable<RuleSet> RuleSets() => Examples.RuleSets();
}
