using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rooms;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

[TestClass]
public sealed class GameTests
{
    [TestMethod]
    [DynamicData(nameof(RuleSets))]
    public void Game_WithAnySettings_ShouldAlwaysAskSomebodyAndComeToAnEnd(RuleSet rules)
    {
        GameState game = GameState.Start(rules, SomeDeal(), Anna).AtRandom(new Random(3), game => game.Winner is null);

        game.Finished.Where(round => round.Result is not null).ShouldAllBe(round => round.Play.Points.First + round.Play.Points.Second == CardValues.AllPoints);
    }

    [TestMethod]
    public void NextRound_ShouldLetTheNextSeatSpeakFirst()
    {
        // Arrange
        GameState bid = GameState.Start(RuleSet.House, SomeDeal(), Beat).AtRandom(new Random(1), game => !game.Round.IsOver);
        GameState nobodyBid = AllPass(RuleSet.House);

        // Assert
        bid.NextRound(SomeDeal()).Round.Opener.ShouldBe(Carla);
        nobodyBid.NextRound(SomeDeal()).Round.Opener.ShouldBe(Carla);
        AllPass(RuleSet.House with { NobodyBids = NobodyBids.SameSeatOpens }).NextRound(SomeDeal()).Round.Opener.ShouldBe(Beat);

        static GameState AllPass(RuleSet rules) =>
            GameState.Start(rules, SomeDeal(), Beat).With(Beat, Answer.Pass).With(Carla, Answer.Pass).With(Dario, Answer.Pass).With(Anna, Answer.Pass);
    }

    [TestMethod]
    [DataRow(BothReachTarget.RoundWinner)]
    [DataRow(BothReachTarget.HigherScore)]
    public void Game_WhenBothTeamsReachTheTarget_ShouldBeWonAsTheRulesSay(BothReachTarget setting)
    {
        RuleSet rules = RuleSet.Published with { Target = 500, BothReachTarget = setting };
        int decidedByTheRule = 0;

        for (int seed = 0; seed < 300; seed++)
        {
            // Act: small bids, so that both teams get near the target together
            Random random = new(seed);
            GameState game = PlayedFor60(GameState.Start(rules, SomeDeal(seed), Anna), random);

            while (game.Winner is null)
            {
                game = PlayedFor60(game.NextRound(Deal.Shuffled(random)), random);
            }

            // Assert: only the games in which the two rules would name different winners
            Team higher = game.Score.First > game.Score.Second ? Team.First : Team.Second;
            Team lastRound = game.Round.Result!.Winner;

            if (Math.Min(game.Score.First, game.Score.Second) >= game.Target && higher != lastRound)
            {
                game.Winner.ShouldBe(setting == BothReachTarget.RoundWinner ? lastRound : higher);
                decidedByTheRule++;
            }
        }

        decidedByTheRule.ShouldBeGreaterThan(0);

        static GameState PlayedFor60(GameState game, Random random)
        {
            GameState current = game.With(game.Round.Asked, Bid(60));

            while (!current.Round.Bidding.IsOver)
            {
                current = current.With(current.Round.Asked, current.Round.Question == Question.Speak ? Answer.Pass : Answer.Nothing);
            }

            return current.AtRandom(random, played => !played.Round.IsOver);
        }
    }

    [TestMethod]
    public void View_OfASeat_ShouldNeverTellMoreThanThatSeatKnows()
    {
        Random random = new(5);
        GameState game = GameState.Start(RuleSet.House, SomeDeal(), Anna).With(Anna, Bid(80)).With(Dario, Answer.Nothing);

        while (!game.Round.IsOver)
        {
            foreach (Seat seat in Seat.All)
            {
                GameView view = GameView.Of(game, seat);
                view.Hand.ShouldBe(game.Round.HandOf(seat).ToList());
                view.Calls.ShouldAllBe(call => call.Answer != Answer.Nothing);
                IEnumerable<Card> visible = view.Hand.Concat(view.Tricks.SelectMany(trick => trick.Cards)).Concat(view.CurrentTrick?.Cards ?? []);
                CardSet hidden = CardSet.Of(Seat.All.Where(other => other != seat).SelectMany(other => game.Round.HandOf(other).ToList()));
                visible.ShouldAllBe(card => !hidden.Contains(card));
            }

            game = game.WithAnyAnswer(random);
        }
    }

    [TestMethod]
    public void Answer_ForEveryNumber_ShouldHaveOneMeaningAndLeadBackToItsNumber()
    {
        foreach (int number in Enumerable.Range(0, 40).Concat(Enumerable.Range(64, Answer.Count - 64)))
        {
            Answer answer = new(number);

            if (answer.Kind == AnswerKind.Bid && answer.Bid is null)
            {
                continue;
            }

            Answer again = answer.Card is { } card ? Answer.Play(card) : answer.Bid is { } bid ? Answer.Say(bid) : answer;
            again.ShouldBe(answer);
        }
    }

    [TestMethod]
    [DynamicData(nameof(RuleSets))]
    public void AiPlayer_WithAnySettings_ShouldGiveAllowedAnswersOnly(RuleSet rules)
    {
        foreach (AiSettings settings in new[] { new AiSettings { DealsPerCard = 3 }, new AiSettings { DealsPerCard = 3, BidsByNetwork = false, Carelessness = 100, Memory = 0 } })
        {
            IPlayer player = AiPlayer.For(settings, new Random(1));
            GameState game = GameState.Start(rules, SomeDeal(), Anna);

            while (!game.Round.IsOver)
            {
                game = game.With(game.Round.Asked, player.Decide(GameView.Of(game, game.Round.Asked)));
            }

            game.Round.Result.ShouldNotBeNull();
        }
    }

    private static IEnumerable<RuleSet> RuleSets()
    {
        yield return RuleSet.House;
        yield return RuleSet.Published;
        yield return RuleSet.House with { Doubling = Doubling.None, General = General.None, BidStep = 5, Counting = Counting.Points, NoTrumpGames = false };
        yield return RuleSet.House with { SidiChance = SidiChance.InTurn, AfterPassing = AfterPassing.OutForThisRound, NobodyBids = NobodyBids.SameSeatOpens };
        yield return RuleSet.Published with { MatchBonus = false, Bid157 = false, Undertrumping = Undertrumping.Always };
    }
}
