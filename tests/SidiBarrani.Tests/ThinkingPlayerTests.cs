using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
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

/// <summary>
/// Whole situations with one clearly right answer: a player that thinks for the wrong team or in the wrong seat fails here.
/// </summary>
[TestClass]
public sealed class ThinkingPlayerTests
{
    // Anna has hearts from the ace down to the eight and the ace of spades. She plays Obenabe and leads one after the other.
    private const string Anna9 = "hearts-ace hearts-king hearts-queen hearts-jack hearts-10 hearts-9 hearts-8 spades-ace clubs-6";

    [TestMethod]
    [DataRow(0, "at first sight")]
    [DataRow(64, "after a thought")]
    public void Decide_WhenTheOthersBidHighInASuitOfWhichOneHasTheBest_ShouldSaySidi(int guesses, string when)
    {
        // Arrange: Dario bids 140 in hearts, and Anna has the five best of them and three aces
        GameState game = GameOf("hearts-jack hearts-9 hearts-ace hearts-king hearts-queen spades-ace diamonds-ace clubs-ace clubs-6", Dario)
            .With(Dario, Bid(140));

        // Act
        Answer answer = PlayerWith(guesses).Decide(GameView.Of(game, Anna));

        // Assert
        answer.ShouldBe(Answer.Sidi, when);
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(64)]
    public void Decide_WithAlmostAllTrumps_ShouldBidThatSuit(int guesses)
    {
        GameState game = GameOf("clubs-jack clubs-9 clubs-ace clubs-king clubs-queen clubs-10 clubs-8 hearts-6 hearts-7", Anna);

        PlayerWith(guesses).Decide(GameView.Of(game, Anna)).Bid.ShouldNotBeNull().Type.ShouldBe(GameType.Clubs);
    }

    [TestMethod]
    [DataRow(0, "there is no time")]
    [DataRow(100, "other AIs have all the workers")]
    public void Decide_WithoutAChanceToThink_ShouldAnswerAtFirstSight(int milliseconds, string why)
    {
        // Arrange: a hand where a thought changes the answer
        GameView view = Enumerable.Range(1, 1000)
            .Select(seed => GameView.Of(GameState.Start(RuleSet.House, SomeDeal(seed), Anna), Anna))
            .First(view => PlayerWith(guesses: 64).Decide(view) != PlayerWith(guesses: 0).Decide(view));
        Workers workers = new(1);
        ThinkingPlayer hurried = new(
            AiPlayer.Bidding,
            AiPlayer.Cards,
            AiSettings.Default,
            strangers: [],
            longest: TimeSpan.FromMilliseconds(milliseconds),
            workers,
            new Random(1));
        Answer? answer = null;

        // Act: the only worker is busy until the answer is there
        workers.Share(tasks: 1, TimeSpan.FromMinutes(1), (_, _) => answer = hurried.Decide(view));

        // Assert
        answer.ShouldBe(PlayerWith(guesses: 0).Decide(view), why);
    }

    [TestMethod]
    public void Decide_WhenNobodyNeedsTheAnswerAnyMore_ShouldStopAtOnce()
    {
        // Arrange: it would wait a minute for the only worker
        GameView view = GameView.Of(GameState.Start(RuleSet.House, SomeDeal(), Anna), Anna);
        Workers workers = new(1);
        using CancellationTokenSource needed = new(TimeSpan.FromMilliseconds(20));
        ThinkingPlayer overtaken = new(
            AiPlayer.Bidding,
            AiPlayer.Cards,
            AiSettings.Default,
            strangers: [],
            longest: TimeSpan.FromMinutes(1),
            workers,
            new Random(1),
            needed.Token);

        // Act and assert
        workers.Share(
            tasks: 1,
            TimeSpan.FromMinutes(2),
            (_, _) => Should.Throw<OperationCanceledException>(() => overtaken.Decide(view)));
    }

    [TestMethod]
    public void AiPlayers_ShouldAllShareTheSameWorkers()
    {
        IPlayer[] ais =
            [.. Enum.GetValues<AiLevel>().Select(level => AiPlayer.For(level.Settings, [], TimeSpan.FromSeconds(1), new Random(1)))];

        ais.Cast<ThinkingPlayer>().Select(ai => ai.Workers).Distinct()
            .ShouldHaveSingleItem("or every table would take half of the processors for itself")
            .Count.ShouldBe(Math.Max(1, Environment.ProcessorCount / 2));
    }

    [TestMethod]
    public void Think_WithOneWorker_ShouldGiveWayAfterEveryGuess()
    {
        // Arrange
        GameView view = GameView.Of(AfterSevenHearts(Beat), Anna);
        ThinkingPlayer alone = new(
            AiPlayer.Bidding,
            AiPlayer.Cards,
            new AiSettings { Guesses = 20 },
            strangers: [],
            longest: TimeSpan.FromMinutes(1),
            new Workers(1),
            new Random(1));

        // Act
        Answer?[] steps = [.. alone.Think(view)];

        // Assert
        steps.Count(step => step is null).ShouldBe(20, "a page has only this thread, and somebody may be waiting for it");
        steps[^1].ShouldBe(PlayerWith(guesses: 20).Decide(view));
    }

    [TestMethod]
    [DataRow(1, "diamonds-6", "the ten would be a present to Anna")]
    [DataRow(2, "diamonds-10", "nobody beats Anna's ace, so the ten is safe with her")]
    [DataRow(3, "diamonds-6", "the ten would be a present to Anna")]
    public void Decide_WhenAnnaLeadsAnAceNobodyBeats_ShouldGiveHerPartnersTenButNotThatOfTheOthers(int seat, string expected, string why)
    {
        // Arrange: whoever is asked has the ten and the six of diamonds left
        Seat asked = new(seat);
        GameState game = AfterSevenHearts(asked);
        game = game.With(Anna, Answer.Play(Card.Parse("spades-ace")));

        while (game.Round.Asked != asked)
        {
            game = game.With(game.Round.Asked, game.Round.AllowedFor(game.Round.Asked)[0]);
        }

        // Act
        Answer answer = PlayerWith(guesses: 64).Decide(GameView.Of(game, asked));

        // Assert
        answer.ShouldBe(Answer.Play(Card.Parse(expected)), why);
    }

    [TestMethod]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    public void Likelihood_OfThePuur_ShouldBeHighestForWhoeverHasBidTheSuit(int bidder)
    {
        // Arrange: Anna looks at a bidding in which only one of the others has said something, and that loudly
        Playout round = new(
            RuleSet.House,
            default,
            new Seat(bidder),
            Seat.All.Select(seat => SomeDeal(4).Hands[seat.Number].Except(Cards("clubs-jack"))).ToList());
        round.Say(Bid(120, GameType.Clubs));

        while (round.Asked != Anna)
        {
            round.Say(round.Allowed.First());
        }

        Look look = new(AiPlayer.Bidding);

        // Act
        look.At(round);
        double[] likelihoods = [.. new[] { Beat, Carla, Dario }.Select(seat => look.LikelihoodOf(Card.Parse("clubs-jack"), seat))];

        // Assert
        likelihoods[bidder - 1].ShouldBe(likelihoods.Max());
        likelihoods.Count(likelihood => likelihood < 0.5).ShouldBe(2);
    }

    [TestMethod]
    public void Decide_OfSomebodyCareless_ShouldSlipInSmallThingsButNotInBigOnes()
    {
        // Arrange: small is which of two diamonds Carla gives to Anna's ace, big what to bid with seven trumps
        GameState small = AfterSevenHearts(Carla).With(Anna, Answer.Play(Card.Parse("spades-ace")));
        small = small.With(Beat, small.Round.AllowedFor(Beat)[0]);
        GameState big = GameOf("clubs-jack clubs-9 clubs-ace clubs-king clubs-queen clubs-10 clubs-8 hearts-6 hearts-7", Anna);
        IPlayer careless = AiPlayer.For(AiLevel.Beginner.Settings, strangers: [], TimeSpan.Zero, new Random(1));

        // Act
        Answer[] cards = [.. Enumerable.Range(0, 200).Select(_ => careless.Decide(GameView.Of(small, Carla)))];
        Answer[] bids = [.. Enumerable.Range(0, 200).Select(_ => careless.Decide(GameView.Of(big, Anna)))];

        // Assert
        cards.Distinct().Count().ShouldBe(2, "it hardly matters which of them she gives");
        bids.ShouldAllBe(bid => bid.Bid != null && bid.Bid.Value.Type == GameType.Clubs);
    }

    [TestMethod]
    public void FirstSight_WithANetworkForOtherEyes_ShouldBeRefused() =>
        Should.Throw<ArgumentException>(() => new FirstSight(bidding: AiPlayer.Cards, cards: AiPlayer.Bidding));

    private static IPlayer PlayerWith(int guesses) =>
        AiPlayer.For(new AiSettings { Guesses = guesses }, strangers: [], TimeSpan.FromMinutes(1), new Random(1));

    // Anna has the given hand, the others what is left.
    private static GameState GameOf(string anna, Seat opener)
    {
        Random random = new(3);
        Card[] others = [.. CardSet.Full.Except(Cards(anna)).ToList()];
        random.Shuffle(others);

        return GameState.Start(RuleSet.House, Deal.FromPack([.. Cards(anna).ToList(), .. others]), opener);
    }

    // Everybody has two cards left, and it is Anna's turn. The others have thrown away what she does not need to see.
    private static GameState AfterSevenHearts(Seat asked)
    {
        string[] others =
        [
            "diamonds-10 diamonds-6 hearts-7 spades-6 spades-7 spades-8 spades-9 spades-10 spades-jack",
            "clubs-7 clubs-8 hearts-6 clubs-9 clubs-10 clubs-jack clubs-queen spades-queen spades-king",
            "clubs-ace clubs-king diamonds-7 diamonds-8 diamonds-9 diamonds-jack diamonds-queen diamonds-king diamonds-ace",
        ];
        // The hand with the ten goes to whoever is asked.
        string[] dealt = [.. Enumerable.Range(0, 3).Select(i => others[(i - (asked.Number - 1) + 3) % 3])];
        List<Card> pack = [.. dealt.Prepend(Anna9).SelectMany(hand => hand.Split(' ').Select(Card.Parse))];
        GameState game = GameState.Start(RuleSet.House, Deal.FromPack(pack), Anna)
            .With(Anna, Bid(60, GameType.Obenabe))
            .With(Beat, Answer.Pass)
            .With(Dario, Answer.Nothing)
            .With(Carla, Answer.Pass)
            .With(Dario, Answer.Pass);

        while (game.Round.HandOf(Anna).Count > 2)
        {
            game = game.With(Anna, Answer.Play(game.Round.HandOf(Anna).OfSuit(Suit.Hearts).ToList()[^1]));

            foreach (Seat seat in new[] { Beat, Carla, Dario })
            {
                // From the back of the list above: the first two cards stay.
                List<Card> hand = [.. dealt[seat.Number - 1].Split(' ').Select(Card.Parse).Where(game.Round.HandOf(seat).Contains)];
                game = game.With(seat, Answer.Play(hand.Last(card => game.Round.AllowedFor(seat).Contains(Answer.Play(card)))));
            }
        }

        return game;
    }
}
