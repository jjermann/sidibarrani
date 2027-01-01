using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>The examples of docs/rules.md → Scoring by example, on rounds that are really played.</summary>
[TestClass]
public sealed class ScoringTests
{
    private const int Match = RuleSet.MatchPoints;
    private const int General = RuleSet.GeneralPoints;
    private const int MostAttempts = 100_000;

    [TestMethod]
    [DataRow(100, 113, Doubling.None, 21, 4)]
    [DataRow(100, 113, Doubling.Sidi, 42, 8)]
    [DataRow(100, 113, Doubling.SidiAndBarrani, 84, 0)]
    [DataRow(100, 96, Doubling.None, 0, 16)]
    [DataRow(100, 96, Doubling.Sidi, 0, 32)]
    [DataRow(100, 96, Doubling.SidiAndBarrani, 0, 64)]
    [DataRow(100, 99, Doubling.None, 0, 16)]
    [DataRow(100, 99, Doubling.Sidi, 0, 32)]
    [DataRow(100, 99, Doubling.SidiAndBarrani, 0, 64)]
    [DataRow(100, Match, Doubling.None, 36, 0)]
    [DataRow(100, Match, Doubling.Sidi, 72, 0)]
    [DataRow(100, Match, Doubling.SidiAndBarrani, 144, 0)]
    [DataRow(Match, Match, Doubling.None, 52, 0)]
    [DataRow(Match, Match, Doubling.Sidi, 104, 0)]
    [DataRow(Match, Match, Doubling.SidiAndBarrani, 208, 0)]
    [DataRow(General, General, Doubling.None, 100, 0)]
    [DataRow(General, General, Doubling.Sidi, 200, 0)]
    [DataRow(General, General, Doubling.SidiAndBarrani, 400, 0)]
    public void Score_ByTheHouseRules_ShouldBeAsInTheExamples(int bid, int cardPoints, Doubling doubled, int bidders, int others) =>
        ResultOf(RuleSet.House, bid, cardPoints, doubled).Score.ShouldBe(new TeamPoints(bidders, others));

    [TestMethod]
    [DataRow(100, 113, Doubling.None, 213, 44)]
    [DataRow(100, 113, Doubling.Sidi, 313, 44)]
    [DataRow(100, 96, Doubling.None, 96, 161)]
    [DataRow(100, 96, Doubling.Sidi, 96, 261)]
    [DataRow(100, 99, Doubling.None, 99, 158)]
    [DataRow(100, 99, Doubling.Sidi, 99, 258)]
    [DataRow(100, Match, Doubling.None, 357, 0)]
    [DataRow(100, Match, Doubling.Sidi, 457, 0)]
    [DataRow(Match, Match, Doubling.None, 514, 0)]
    [DataRow(Match, Match, Doubling.Sidi, 771, 0)]
    public void Score_ByThePublishedRules_ShouldBeAsInTheExamples(int bid, int cardPoints, Doubling doubled, int bidders, int others) =>
        ResultOf(RuleSet.Published, bid, cardPoints, doubled).Score.ShouldBe(new TeamPoints(bidders, others));

    [TestMethod]
    public void Lines_OfAMadeBidWithASidi_ShouldShowEveryStep() =>
        LinesOf(RuleSet.House, ResultOf(RuleSet.House, 100, 113, Doubling.Sidi)).ShouldBe(
        [
            "CardPoints 113 : 44",
            "InTens 11 : 4",
            "Bid 10 : 0",
            "Doubled 21 : 4",
        ]);

    [TestMethod]
    public void Lines_OfAFailedBid_ShouldSayThatTheOwnPointsAreLost() =>
        LinesOf(RuleSet.House, ResultOf(RuleSet.House, 100, 96, Doubling.None)).ShouldBe(
        [
            "CardPoints 96 : 61",
            "InTens 10 : 6",
            "Forfeited -10 : 0",
            "Bid 0 : 10",
        ]);

    [TestMethod]
    public void Lines_WhenOnlyTheBidIsDoubled_ShouldCountInPoints() =>
        LinesOf(RuleSet.Published, ResultOf(RuleSet.Published, 100, 113, Doubling.Sidi)).ShouldBe(
        [
            "CardPoints 113 : 44",
            "Bid 100 : 0",
            "Doubled 100 : 0",
        ]);

    [TestMethod]
    [DataRow(Doubling.None)]
    [DataRow(Doubling.Sidi)]
    [DataRow(Doubling.SidiAndBarrani)]
    public void Lines_ShouldAlwaysAddUpToTheScore(Doubling doubled)
    {
        foreach (RuleSet rules in new[]
                 {
                     RuleSet.House, RuleSet.Published,
                     RuleSet.House with { OthersKeepPointsAfterBarrani = true, BiddersKeepPointsWhenFailed = true }
                 })
        {
            foreach (int cardPoints in new[] { 96, 113, Match })
            {
                RoundResult result = ResultOf(rules, 100, cardPoints, doubled);
                IReadOnlyList<ScoreLine> lines = Scoring.LinesOf(rules, result);

                lines.Skip(rules.Counting == Counting.Tens ? 1 : 0)
                    .Aggregate(default(TeamPoints), (sum, line) => sum.Plus(line.Points))
                    .ShouldBe(result.Score);
            }
        }
    }

    private static IEnumerable<string> LinesOf(RuleSet rules, RoundResult result) =>
        Scoring.LinesOf(rules, result).Select(line => $"{line.Kind} {line.Points.First} : {line.Points.Second}");

    private static RoundResult ResultOf(RuleSet rules, int bid, int cardPoints, Doubling doubled) =>
        Scoring.Of(rules, new Bid(bid, GameType.Hearts), Anna, doubled, OutcomeWith(rules, bid, cardPoints));

    // Plays at random until the first team has exactly these card points. All tricks need cards that make them likely.
    private static Outcome OutcomeWith(RuleSet rules, int bid, int cardPoints)
    {
        Random random = new(cardPoints);

        for (int attempt = 0; attempt < MostAttempts; attempt++)
        {
            CardPlay play = new(
                rules,
                GameType.Hearts,
                cardPoints > CardValues.AllPoints ? StrongHands(random).Hands : Deal.Shuffled(random).Hands,
                Anna);

            while (!play.IsOver)
            {
                play.Play(play.Allowed().ToList().OrderBy(_ => random.Next()).First());
            }

            if (Scoring.CardPointsOf(rules, new Bid(bid, GameType.Hearts), play.Outcome).First == cardPoints)
            {
                return play.Outcome;
            }
        }

        throw new AssertFailedException($"No round brings {cardPoints} points: are all tricks counted right?");
    }

    // Anna and Carla hold all trumps between them.
    private static Deal StrongHands(Random random)
    {
        Card[] trumps = [.. CardSet.AllOf(Suit.Hearts).ToList()];
        Card[] rest = [.. CardSet.Full.Except(CardSet.AllOf(Suit.Hearts)).ToList()];
        random.Shuffle(trumps);
        random.Shuffle(rest);

        return Deal.FromPack([.. trumps[..6], .. rest[..3], .. rest[3..12], .. trumps[6..], .. rest[12..18], .. rest[18..]]);
    }
}
