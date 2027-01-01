using System;
using System.Collections.Concurrent;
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
using SidiBarrani.Training;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>What the learner remembers has to be what really comes of its answers, seen from the right side of the table.</summary>
[TestClass]
public sealed class PracticeTests
{
    private static readonly int[] OnlyLearners = [.. Enumerable.Repeat(PracticeRound.Learner, Seat.Count)];

    [TestMethod]
    [DataRow(0, -1, "Anna has all hearts and takes everything")]
    [DataRow(1, 1, "Beat has them, and she takes nothing")]
    public void Memory_OfACall_ShouldTellWhatEachAnswerBroughtOnTheSameDeal(int withAllHearts, int sign, string why)
    {
        // Arrange: Beat is asked about 60 hearts of Anna, and wants to know what to pass and what a Sidi would bring
        PracticeRound round = Round(withAllHearts);
        round.Round.Say(Bid(60));
        round.GoOn().ShouldBeTrue();

        // Act
        PracticeRound[] asked = round.AskAbout([], [Answer.Pass, Answer.Sidi]);
        ToTheEnd(asked[0]);
        ToTheEnd(asked[1]);
        Memory? afterOne = asked[0].Settle();
        Memory memory = asked[1].Settle().ShouldNotBeNull();

        // Assert: the same tricks, once doubled
        afterOne.ShouldBeNull("only one of the two outcomes is known");
        memory.Seat.ShouldBe(Beat);
        (memory.Gains[0] * sign).ShouldBeGreaterThan(0, why);
        (memory.Gains[1] / memory.Gains[0]).ShouldBe(2, 0.5);
    }

    [TestMethod]
    public void Memory_OfACard_ShouldTellForEachOneWhatItBrought()
    {
        // Arrange: Anna leads
        Playout bid = AfterBidding();
        PracticeRound round = new(bid, OnlyLearners);
        round.GoOn().ShouldBeTrue();

        // Act
        PracticeRound[] asked = round.AskAbout([], [.. round.Cards.ToList().Select(Answer.Play)]);
        Array.ForEach(asked, ToTheEnd);
        Memory memory = asked.Select(line => line.Settle()).ToList().OfType<Memory>().ShouldHaveSingleItem();

        // Assert: the same as playing the round out by hand, everybody with the first card they may play
        memory.IsAboutCards.ShouldBeTrue();
        memory.Answers.Count.ShouldBe(9);
        memory.Gains.ShouldBe(memory.Answers.Select(answer =>
        {
            CardPlay play = bid.Tricks.Play;
            play.Play(answer.Card!.Value);

            while (!play.IsOver)
            {
                play.Play(play.Allowed().First);
            }

            return WinChance.GainOf(
                RuleSet.House,
                default,
                Scoring.Of(RuleSet.House, new Bid(60, GameType.Obenabe), Anna, Doubling.None, play.Outcome),
                Team.First);
        }));
        memory.Gains.Distinct().Count().ShouldBeGreaterThan(1, "it matters what she leads");
    }

    [TestMethod]
    public void Memory_ShouldKnowWhoReallyHoldsTheHiddenCards()
    {
        // Arrange: hearts for Anna, spades for Beat, diamonds for Carla, clubs for Dario
        PracticeRound round = Round(withAllHearts: 0);
        round.Round.Say(Bid(60));
        round.GoOn();

        // Act
        PracticeRound[] asked = round.AskAbout([], [Answer.Pass, Answer.Sidi]);
        Array.ForEach(asked, ToTheEnd);
        Memory memory = asked.Select(line => line.Settle()).OfType<Memory>().Single();

        // Assert: Carla sits one step after Beat, Dario two, Anna three
        memory.Holders.Chunk(Card.RanksPerSuit).Select(suit => suit.Distinct().Single()).ShouldBe(new byte[] { 3, 0, 1, 2 });
    }

    [TestMethod]
    public void Step_ShouldLetEverybodyGiveTheAnswerTheyExpectMostOf()
    {
        // Arrange: everybody likes 60 hearts best, and then to pass; of the cards the highest number
        PracticeHall hall = new(tables: 6, () => new PracticeRound(SomePlayout(), [0, 0, 0, 0]));
        Habit habit = new((Bid(60), 2), (Answer.Pass, 1));

        // Act
        while (hall.Finished.Count < 6)
        {
            hall.Step(_ => habit, new Curiosity());
        }

        // Assert
        hall.Finished.ShouldAllBe(round => round.Round.Result!.Bid == new Bid(60, GameType.Hearts));
        hall.Finished.ShouldAllBe(round => round.Round.Result!.BidBy == round.Round.Opener);
        hall.Finished.Select(round => round.Round.Result!.CardPoints).Distinct().Count().ShouldBe(1, "the same cards on the same deal");
    }

    [TestMethod]
    public void Step_WhileLearning_ShouldAskAboutTheBestCallWithAnotherOneAndAboutEveryCard()
    {
        // Arrange
        PracticeHall hall = new(tables: 6, () => new PracticeRound(SomePlayout(), OnlyLearners));
        Habit habit = new((Bid(60), 2), (Answer.Pass, 1));
        List<Memory> memories = [];

        // Act
        for (int i = 0; i < 80; i++)
        {
            memories.AddRange(hall.Step(_ => habit, new Curiosity(AsksAboutCalls: 1, AsksAboutCards: 0.2)));
        }

        // Assert
        Memory[] calls = [.. memories.Where(memory => !memory.IsAboutCards)];
        Memory[] cards = [.. memories.Where(memory => memory.IsAboutCards)];
        calls.ShouldNotBeEmpty();
        calls.ShouldAllBe(memory => memory.Answers.Count == 2 && memory.Answers[0] != memory.Answers[1]);
        calls.ShouldContain(memory => memory.Answers[0] == Bid(60));
        cards.ShouldNotBeEmpty();
        cards.ShouldAllBe(memory => memory.Answers.Count > 1 && memory.Answers.Distinct().Count() == memory.Answers.Count);
    }

    [TestMethod]
    public void Step_WhenSomebodyTriesThingsOut_ShouldStillCompareWhatTheUsualPlayBrings()
    {
        // Arrange: the same deal at every table, and at the tables everybody plays any card
        PracticeHall hall = new(tables: 20, () => new PracticeRound(AfterBidding(), OnlyLearners));
        Habit habit = new((Answer.Pass, 1));
        List<Memory> memories = [];

        // Act
        for (int i = 0; i < 40; i++)
        {
            memories.AddRange(hall.Step(_ => habit, new Curiosity(Tries: 1, AsksAboutCards: 1)));
        }

        // Assert: what Anna leads first brings the same at all of them
        List<Memory> first = [.. memories.Where(memory => memory.Answers.Count == 9)];
        first.Count.ShouldBeGreaterThan(10);
        first.ShouldAllBe(memory => memory.Gains.SequenceEqual(first[0].Gains));
    }

    [TestMethod]
    public void Step_WithAPartnerAtTheTable_ShouldOnlyLearnFromTheOwnChoices()
    {
        // Arrange: Anna and Carla learn, Beat and Dario are others
        PracticeHall hall = new(tables: 6, () => new PracticeRound(SomePlayout(), [PracticeRound.Learner, 0, PracticeRound.Learner, 0]));
        Habit habit = new((Bid(60), 2), (Answer.Pass, 1));
        List<Memory> memories = [];

        // Act
        for (int i = 0; i < 60; i++)
        {
            memories.AddRange(hall.Step(_ => habit, new Curiosity(AsksAboutCalls: 1, AsksAboutCards: 1)));
        }

        // Assert
        memories.Select(memory => memory.Seat).Distinct().ShouldBe([Anna, Carla], ignoreOrder: true);
    }

    [TestMethod]
    public void Step_WithPlainPeople_ShouldLetThemSayWhatTheyWant()
    {
        // Arrange
        PracticeHall hall = new(tables: 6, () => new PracticeRound(SomePlayout(), [0, 0, 0, 0]));
        PlainPerson person = new(new Habit());
        Playout expected = SomePlayout();

        while (expected.IsBidding)
        {
            expected.Say(PlainPerson.CallOf(expected, [.. expected.Allowed]));
        }

        // Act
        while (hall.Finished.Count < 6)
        {
            hall.Step(_ => person, new Curiosity());
        }

        // Assert
        hall.Finished.ShouldAllBe(round => round.Round.Calls.SequenceEqual(expected.Calls));
    }

    [TestMethod]
    [DataRow(0, 0, 1, 0, 0, "there is nobody else")]
    [DataRow(2, 0, 0.4, 0.3, 0, "partners alone")]
    [DataRow(0, 1, 0.2, 0.6, 0.3, "a stranger alone")]
    [DataRow(2, 1, 0.2, 0.6, 0.3, "both")]
    public void SeatPlan_ShouldLeaveTheLearnerMoreOftenWithOthersOnceThereAreStrangers(
        int partners,
        int strangers,
        double onlyLearners,
        double othersOpposite,
        double oneAgainstThree,
        string who)
    {
        // Arrange
        Random random = new(1);

        // Act
        int[][] tables = [.. Enumerable.Range(0, 20_000).Select(_ => Learner.SeatPlan(random, partners, strangers))];

        // Assert
        ShareWhere(seats => SeatsOfTheLearner(seats) == 4).ShouldBe(onlyLearners, 0.02, who);
        ShareWhere(seats => seats[0] != seats[2]).ShouldBe(othersOpposite, 0.02, who);
        ShareWhere(seats => SeatsOfTheLearner(seats) is 1 or 3).ShouldBe(oneAgainstThree, 0.02, who);

        double ShareWhere(Func<int[], bool> isSo) => (double)tables.Count(isSo) / tables.Length;

        static int SeatsOfTheLearner(int[] seats) => seats.Count(seat => seat == PracticeRound.Learner);
    }

    [TestMethod]
    public void Arena_BetweenTwoWhoDoTheSame_ShouldEndInADraw()
    {
        Habit habit = new((Bid(60), 2), (Answer.Pass, 1));

        Standing standing = Arena.Compare(habit, habit, RuleSet.House, deals: 50);

        (standing.Tens, standing.Margin).ShouldBe((0, 0), "every deal is played twice with the sides exchanged");
    }

    [TestMethod]
    public void Arena_AgainstSomebodyWhoBidsMuchTooHigh_ShouldBeWonClearly()
    {
        Habit modest = new((Answer.Pass, 1));
        Habit reckless = new((Bid(RuleSet.GeneralPoints, GameType.Undenufe), 2), (Answer.Pass, 1));

        Arena.Compare(modest, reckless, RuleSet.House, deals: 50).Tens.ShouldBeGreaterThan(20);
    }

    [TestMethod]
    public void Arena_WithAPartnerForEach_ShouldOnlyMeasureTheTwo()
    {
        // Arrange: the partners outbid everybody, and fail
        Habit habit = new((Bid(60), 2), (Answer.Pass, 1));
        Habit reckless = new((Bid(RuleSet.GeneralPoints, GameType.Undenufe), 2), (Answer.Pass, 1));

        // Act
        Standing standing = Arena.Compare(habit, habit, RuleSet.House, deals: 50, partner: reckless);

        // Assert
        (standing.Tens, standing.Margin).ShouldBe((0, 0), "both have the same partner");
        standing.BidsMade.ShouldBeLessThan(10, "the partners have bid");
    }

    [TestMethod]
    public void Arena_WithStrangers_ShouldLetTheOthersSeeWhoTheyAre()
    {
        // Arrange: one and the other have a stranger opposite, and the partner of whoever plays against them is one too
        List<string> seen = [];
        Observer one = new(seen);
        Observer other = new(seen);
        Habit stranger = new((Answer.Pass, 1));

        // Act
        Arena.Compare(one, other, RuleSet.House, deals: 20, partner: stranger, strangers: [stranger]);
        string[] withStranger = [.. seen.Distinct()];
        seen.Clear();
        Arena.Compare(one, other, RuleSet.House, deals: 20, partner: stranger);

        // Assert
        withStranger.ShouldBe(["partner previous", "next partner"], ignoreOrder: true);
        seen.Distinct().ShouldBe([""], "nobody has said that they are strangers");
    }

    [TestMethod]
    public void Duel_WithStrangers_ShouldTellEverybodyWhereTheySit()
    {
        // Arrange: one and the other have a stranger opposite, and everybody passes
        ConcurrentBag<(string Who, Seat Seat, IReadOnlyList<Seat> Strangers)> seen = [];
        PlayerMaker one = Noting("one");
        PlayerMaker other = Noting("other");
        PlayerMaker stranger = Noting("stranger");

        // Act
        Duel.Between(one, other, RuleSet.House, TimeSpan.Zero, partner: stranger, strangers: [stranger]);
        (string Who, Seat Seat, IReadOnlyList<Seat> Strangers)[] withStranger = [.. seen];
        seen.Clear();
        Duel.Between(one, other, RuleSet.House, TimeSpan.Zero);

        // Assert
        withStranger.ShouldAllBe(asked => asked.Strangers.SequenceEqual(new[] { Carla, Dario }));
        withStranger.ShouldAllBe(asked => asked.Strangers.Contains(asked.Seat) == (asked.Who == "stranger"));
        withStranger.Where(asked => asked.Who == "one").Select(asked => asked.Seat).Distinct().ShouldBe([Anna, Beat], ignoreOrder: true);
        seen.ShouldAllBe(asked => asked.Strangers.Count == 0);
        seen.Where(asked => asked.Who == "one").Select(asked => asked.Seat).Distinct().ShouldBe(Seat.All, ignoreOrder: true);

        PlayerMaker Noting(string who) => (strangers, _) => new Stubborn(Answer.Pass, view => seen.Add((who, view.Seat, strangers)));
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void Duel_AgainstSomebodyWhoBidsMuchTooHigh_ShouldBeWon(bool withPartner)
    {
        PlayerMaker modest = (_, _) => new Stubborn(Answer.Pass);
        PlayerMaker reckless = (_, _) => new Stubborn(Bid(RuleSet.GeneralPoints, GameType.Undenufe));

        Duel.Between(modest, reckless, RuleSet.House, TimeSpan.Zero, withPartner ? modest : null).ShouldStartWith("+");
        Duel.Between(reckless, modest, RuleSet.House, TimeSpan.Zero, withPartner ? modest : null).ShouldStartWith("-");
    }

    private static Playout SomePlayout() => new(RuleSet.House, default, Anna, SomeDeal().Hands);

    // Anna has bid 60 Obenabe and leads.
    private static Playout AfterBidding()
    {
        Playout round = SomePlayout();
        Array.ForEach([Bid(60, GameType.Obenabe), Answer.Pass, Answer.Nothing, Answer.Pass, Answer.Pass], round.Say);

        return round;
    }

    // Everybody has a whole suit.
    private static PracticeRound Round(int withAllHearts) => new(
        new Playout(
            RuleSet.House,
            default,
            Anna,
            [.. Seat.All.Select(seat => CardSet.AllOf((Suit)seat.StepsAfter(new Seat(withAllHearts))))]),
        OnlyLearners);

    private static void ToTheEnd(PracticeRound round)
    {
        while (round.GoOn())
        {
            round.Round.Say(round.Round.IsBidding ? round.Calls[0] : Answer.Play(round.Cards.First));
        }
    }

    /// <summary>Somebody who always likes the same calls, and the card with the highest number.</summary>
    private sealed class Habit(params (Answer Call, float Value)[] favourites) : IBrain
    {
        public float[] ValuesOfCalls(IReadOnlyList<PracticeRound> asked, SightBuffer sights)
        {
            float[] values = new float[sights.Count * Network.Calls];

            for (int i = 0; i < sights.Count; i++)
            {
                Array.ForEach(favourites, favourite => values[(i * Network.Calls) + favourite.Call.Number - Card.Count] = favourite.Value);
            }

            return values;
        }

        public byte[] BestCards(SightBuffer sights, long[] allowed) =>
            [.. allowed.Select(cards => (byte)new CardSet((ulong)cards).ToList()[^1].Number)];
    }

    /// <summary>Somebody who always says the same as long as it is allowed, otherwise the first thing that is.</summary>
    private sealed class Stubborn(Answer favourite, Action<GameView>? note = null) : IPlayer
    {
        public Answer Decide(GameView view)
        {
            note?.Invoke(view);

            return view.Allowed.Contains(favourite) ? favourite : view.Allowed[0];
        }
    }

    /// <summary>Somebody who always passes, and notes which of the others are strangers.</summary>
    private sealed class Observer(List<string> seen) : IBrain
    {
        private Habit Passing { get; } = new((Answer.Pass, 1));

        public float[] ValuesOfCalls(IReadOnlyList<PracticeRound> asked, SightBuffer sights)
        {
            seen.AddRange(asked.Select(round =>
            {
                Seat own = round.Round.Asked;
                (string Name, Seat Seat)[] others = [("next", own.Next), ("partner", own.Partner), ("previous", own.Previous)];

                return string.Join(' ', others.Where(each => round.Round.AreStrangers(own, each.Seat)).Select(each => each.Name));
            }));

            return Passing.ValuesOfCalls(asked, sights);
        }

        public byte[] BestCards(SightBuffer sights, long[] allowed) => Passing.BestCards(sights, allowed);
    }
}
