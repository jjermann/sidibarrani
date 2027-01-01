using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Server.Rooms;
using SidiBarrani.Server.Screens;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>The counting aid says what everybody at the table could have counted, and it is never wrong.</summary>
[TestClass]
public sealed class CountTests
{
    private const int Match = RuleSet.MatchPoints;
    private const int General = RuleSet.GeneralPoints;

    /// <summary>A Match counts no more than its cards, so there is no General either.</summary>
    private static readonly RuleSet WithoutBonus = new RuleSet { MatchBonus = false }.ChangedFrom(RuleSet.House);

    /// <summary>Anna has all hearts, Beat all spades, Carla all diamonds, Dario all clubs: in hearts Anna takes every trick.</summary>
    private static readonly Deal EverybodyASuit = Deal.FromPack(CardSet.Full.ToList());

    [TestMethod]
    [DataRow(90, 0, 0, "", null, "nothing is played yet")]
    [DataRow(90, 89, 40, "01", null, "one point is missing")]
    [DataRow(90, 90, 40, "01", true, "exactly as many are enough")]
    [DataRow(90, 60, 67, "01", null, "90 are left for the bidders")]
    [DataRow(90, 60, 68, "01", false, "only 89 are")]
    [DataRow(90, 89, 68, "01", false, "it was the last trick")]
    [DataRow(157, 120, 0, "02", null, "every trick so far")]
    [DataRow(157, 120, 0, "012", null, "the others have a trick, but without points")]
    [DataRow(157, 120, 2, "012", false, "they have a jack")]
    [DataRow(157, 157, 0, "012", true, "all points without all tricks")]
    [DataRow(157, 157, 0, "02", true, "all tricks are more than enough")]
    [DataRow(Match, 0, 0, "", null, "nothing is played yet")]
    [DataRow(Match, 120, 0, "02", null, "every trick so far")]
    [DataRow(Match, 0, 0, "1", false, "the others have a trick, although without points")]
    [DataRow(Match, 157, 0, "012", false, "all points are not all tricks")]
    [DataRow(Match, 157, 0, "02", true, "all tricks")]
    [DataRow(Match, 157, 0, "0", true, "all tricks by one alone are even more")]
    [DataRow(General, 0, 0, "", null, "nothing is played yet, so one alone can still take all")]
    [DataRow(General, 120, 0, "0", null, "only the bidder has tricks")]
    [DataRow(General, 120, 0, "2", null, "only the partner has")]
    [DataRow(General, 120, 0, "02", false, "both have")]
    [DataRow(General, 0, 0, "1", false, "an opponent has one")]
    [DataRow(General, 157, 0, "2", true, "all tricks by one alone")]
    [DataRow(General, 157, 0, "02", false, "it is only a Match")]
    public void Bid_AsFarAsTheTricksTell_ShouldBeMadeFailedOrOpen(
        int bid,
        int bidders,
        int others,
        string seatsWithTricks,
        bool? expected,
        string why) =>
        ShouldBeMade(RuleSet.House, bid, new TeamPoints(bidders, others), seatsWithTricks, expected, why);

    [TestMethod]
    [DataRow(150, 149, 0, "02", null, "one point is missing")]
    [DataRow(150, 150, 0, "02", true, "the points are there")]
    [DataRow(157, 0, 0, "", null, "nothing is played yet")]
    [DataRow(157, 120, 0, "012", null, "the others have a trick, but without points")]
    [DataRow(157, 120, 2, "012", false, "they have a jack")]
    [DataRow(157, 157, 0, "02", true, "all tricks count as much as all points")]
    public void Bid_WithoutABonusForTheMatch_ShouldBeMadeByItsPointsAlone(
        int bid,
        int bidders,
        int others,
        string seatsWithTricks,
        bool? expected,
        string why) =>
        ShouldBeMade(WithoutBonus, bid, new TeamPoints(bidders, others), seatsWithTricks, expected, why);

    [TestMethod]
    public void Count_UnlessTheTableCountsAlong_ShouldNotBeSent()
    {
        Room playing = Running().AfterBidding().AfterCards(6);

        CountOf(Running()).ShouldBeNull();
        CountOf(playing).ShouldBeNull();
        CountOf(Running().AfterBidding().AfterCards(36)).ShouldBeNull();
        CountOf(CountingAlong(playing)).ShouldNotBeNull("it can be switched on in the middle of a round");
    }

    [TestMethod]
    public void Count_BeforeTheFirstCard_ShouldKnowNothingButTheTrumps()
    {
        CountScreen nothing = new(default, TrumpsLeft: null, IsMade: null);
        Room room = CountingAlong(Running());

        CountOf(room).ShouldBe(nothing);
        CountOf(room.After(Bid(80))).ShouldBe(nothing, "another suit may still become trump");
        CountOf(room.AfterBidding()).ShouldBe(nothing with { TrumpsLeft = 9 });
        CountOf(room.After(Answer.Pass, Answer.Pass, Answer.Pass, Answer.Pass)).ShouldBe(nothing, "nobody has bid");
    }

    [TestMethod]
    public void Count_InTheMiddleOfATrick_ShouldKnowTheTrumpAndWaitWithThePoints()
    {
        // Arrange
        Room before = CountingAlong(Running(EverybodyASuit)).AfterBidding(Bid(40));

        // Act
        Room open = before.After([.. "hearts-jack spades-ace diamonds-10".Split(' ').Select(Card.Parse).Select(Answer.Play)]);
        Room full = open.After(Answer.Play(Card.Parse("clubs-king")));

        // Assert
        CountOf(open).ShouldBe(new CountScreen(default, TrumpsLeft: 8, IsMade: null));
        CountOf(full).ShouldBe(new CountScreen(new UsAndThem(45, 0), TrumpsLeft: 8, IsMade: true), "and not in tens");
        CountOf(full.Cleared()).ShouldBe(CountOf(full));
        RoomScreenMapper.Map(full, Friend, left: null).Table!.Count.ShouldBe(
            new CountScreen(new UsAndThem(0, 45), TrumpsLeft: 8, IsMade: true),
            "from the other side, and Anna has still made it");
    }

    [TestMethod]
    [DataRow(157, null)]
    [DataRow(Match, false)]
    public void Count_WhenTheOthersTakeATrickWithoutPoints_ShouldKnowThatTheMatchHasFailedAndNothingElse(int bid, bool? expected)
    {
        // Arrange: Anna leads her only spade
        CardSet annas = Cards("spades-6 hearts-6 hearts-7 hearts-8 hearts-10 hearts-jack hearts-queen hearts-king hearts-ace");
        CardSet carlas = CardSet.AllOf(Suit.Diamonds).Without(Card.Parse("diamonds-6")).With(Card.Parse("hearts-9"));
        CardSet darios = CardSet.AllOf(Suit.Clubs).Without(Card.Parse("clubs-6")).With(Card.Parse("diamonds-6"));
        CardSet beats = CardSet.Full.Except(annas).Except(carlas).Except(darios);
        Room room = CountingAlong(Running(Deal.FromPack([.. new[] { annas, beats, carlas, darios }.SelectMany(hand => hand.ToList())])));

        // Act
        Room played = room.AfterBidding(Bid(bid))
            .After([.. "spades-6 spades-9 diamonds-7 diamonds-6".Split(' ').Select(Card.Parse).Select(Answer.Play)]);

        // Assert
        CountOf(played).ShouldBe(new CountScreen(default, TrumpsLeft: 9, expected));
    }

    [TestMethod]
    public void Count_AfterTheLastTrick_ShouldBeThatOfTheResultUntilTheNextDeal()
    {
        foreach ((RuleSet rules, int expected) in new[] { (RuleSet.House, General), (RuleSet.Published, Match), (WithoutBonus, 157) })
        {
            // Arrange: Anna takes one trick after the other, the one with the aces last
            Room room = CountingAlong(Running(EverybodyASuit, rules)).AfterBidding(Bid(100));

            // Act
            CountScreen? beforeTheLastCard = CountOf(room.AfterCards(35));
            Room over = room.AfterCards(36);
            Room next = over.Cleared().Ready(Me).Ready(Friend).Deal(SomeDeal(), Anna);

            // Assert
            beforeTheLastCard.ShouldBe(new CountScreen(new UsAndThem(108, 0), TrumpsLeft: 0, IsMade: true));
            CountOf(over).ShouldBe(new CountScreen(new UsAndThem(expected, 0), TrumpsLeft: 0, IsMade: true));
            CountOf(over.Cleared()).ShouldBe(CountOf(over));
            CountOf(next).ShouldBe(new CountScreen(default, TrumpsLeft: null, IsMade: null));
        }
    }

    [TestMethod]
    [DynamicData(nameof(RuleSets))]
    public void Count_AtEveryMomentOfManyRounds_ShouldFitTheCardsAndNeverTakeAMarkBack(RuleSet rules)
    {
        Random random = new(1);
        List<(bool? Mark, int CardsLeft)> marks = [];

        foreach (int bid in rules.BidPoints())
        {
            foreach (GameType type in GameTypes.All.Where(type => rules.NoTrumpGames || type.HasTrump))
            {
                // Act: Anna speaks first, and in every second round Beat plays
                Answer[] before = random.Next(2) == 0 ? [] : [Answer.Pass];
                Room room = CountingAlong(Running(Deal.Shuffled(random), rules)).After(before).AfterBidding(Bid(bid, type));
                bool? mark = null;

                while (!room.Game!.Round.IsOver)
                {
                    IReadOnlyList<Answer> allowed = room.Game.Round.AllowedFor(room.Game.Round.Asked);
                    room = room.After(allowed[random.Next(allowed.Count)]);

                    // Assert
                    Round round = room.Game!.Round;
                    TeamPoints points = round.Result?.CardPoints ?? round.Play.Points;
                    Card[] hands = [.. Seat.All.SelectMany(seat => round.HandOf(seat).ToList())];
                    CountScreen annas = CountOf(room)!;
                    CountScreen beats = RoomScreenMapper.Map(room, Friend, left: null).Table!.Count!;

                    annas.CardPoints.ShouldBe(new UsAndThem(points.First, points.Second));
                    annas.TrumpsLeft.ShouldBe(type.HasTrump ? hands.Count(card => type.IsTrump(card)) : null);
                    beats.ShouldBe(annas with { CardPoints = new UsAndThem(points.Second, points.First) });
                    (mark is null || mark == annas.IsMade).ShouldBeTrue("what was certain once stays so");
                    marks.AddRange(mark == annas.IsMade ? [] : [(annas.IsMade, hands.Length)]);
                    mark = annas.IsMade;
                }

                mark.ShouldBe(room.Game.Round.Result!.IsMade);
            }
        }

        marks.ShouldContain(mark => mark.Mark == true && mark.CardsLeft > 0);
        marks.ShouldContain(mark => mark.Mark == false && mark.CardsLeft > 0);
        marks.ShouldAllBe(mark => mark.CardsLeft % 4 == 0, "a mark comes with the fourth card of a trick");
    }

    private static IEnumerable<RuleSet> RuleSets() => Examples.RuleSets();

    private static Room CountingAlong(Room room) => room.ChangePace(Me, room.Pace with { CountAlong = true });

    private static CountScreen? CountOf(Room room) => RoomScreenMapper.Map(room, Me, left: null).Table!.Count;

    // For both teams: Anna bids for the first one, Beat with the same luck for the second.
    private static void ShouldBeMade(RuleSet rules, int points, TeamPoints soFar, string seatsWithTricks, bool? expected, string why)
    {
        Bid bid = new(points, GameType.Hearts);
        int winners = seatsWithTricks.Sum(seat => 1 << (seat - '0'));
        int nextWinners = seatsWithTricks.Sum(seat => 1 << new Seat(seat - '0').Next.Number);

        Scoring.IsMade(rules, bid, Anna, new Outcome(soFar, winners)).ShouldBe(expected, why);
        Scoring.IsMade(rules, bid, Beat, new Outcome(new TeamPoints(soFar.Second, soFar.First), nextWinners)).ShouldBe(expected, why);
    }
}
