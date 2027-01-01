using System.Collections.Generic;
using System.Numerics;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Game.Rounds;

/// <summary>From nine tricks to what is written down. Examples: docs/rules.md → Scoring by example.</summary>
public static class Scoring
{
    private const int Ten = 10;
    private const int HalfOfTen = 5;

    /// <summary>Points in the unit in which the settings count.</summary>
    public static int Written(RuleSet rules, int points) => rules.Counting == Counting.Tens ? (points + HalfOfTen) / Ten : points;

    /// <summary>What is written down, in tens: the same for every way of counting.</summary>
    public static int InTens(RuleSet rules, int written) => rules.Counting == Counting.Tens ? written : (written + HalfOfTen) / Ten;

    public static int FactorOf(Doubling doubled) => doubled switch { Doubling.Sidi => 2, Doubling.SidiAndBarrani => 4, _ => 1 };

    /// <summary>The card points, also of a round that still goes on: a Match or a General is only made with the last trick.</summary>
    public static TeamPoints CardPointsOf(RuleSet rules, Bid bid, Outcome outcome)
    {
        bool isGeneral = BitOperations.PopCount((uint)outcome.Winners) == 1
            && (rules.General == General.Always || bid.Points == RuleSet.GeneralPoints);
        Team? all = outcome.Left > 0 ? null
            : outcome.Points.Second == 0 && (outcome.Winners & 0b1010) == 0 ? Team.First
            : outcome.Points.First == 0 && (outcome.Winners & 0b0101) == 0 ? Team.Second
            : null;

        return all is { } team
            ? TeamPoints.For(team, isGeneral ? RuleSet.GeneralPoints : rules.MatchBonus ? RuleSet.MatchPoints : CardValues.AllPoints, 0)
            : outcome.Points;
    }

    /// <summary>
    /// Whether a bid is made as far as the tricks tell: true once its team has the points, false once it can no longer get them, and null
    /// as long as both can happen. That takes only what everybody at the table has seen.
    /// </summary>
    public static bool? IsMade(RuleSet rules, Bid bid, Seat bidBy, Outcome soFar)
    {
        // At best the bidders take everything that is still to come, and before the first trick one of them alone.
        Outcome atBest = new(
            soFar.Points.Plus(TeamPoints.For(bidBy.Team, soFar.Left, 0)),
            soFar.Winners == 0 ? 1 << bidBy.Number : soFar.Winners);

        return IsEnough(soFar) ? true : IsEnough(atBest) ? null : false;

        bool IsEnough(Outcome outcome) => CardPointsOf(rules, bid, outcome).Of(bidBy.Team) >= bid.Points;
    }

    public static RoundResult Of(RuleSet rules, Bid bid, Seat bidBy, Doubling doubled, Outcome outcome)
    {
        Team bidders = bidBy.Team;
        TeamPoints cardPoints = CardPointsOf(rules, bid, outcome);
        bool isMade = cardPoints.Of(bidders) >= bid.Points;
        int factor = FactorOf(doubled);
        int cardFactor = rules.Multiplies == Multiplies.WholeResult ? factor : 1;
        TeamPoints counted = CountedOf(rules, bidders, doubled, cardPoints, isMade);
        TeamPoints bidCounted = TeamPoints.For(isMade ? bidders : bidders.Other, Written(rules, bid.Points), 0);

        return new RoundResult
        {
            Bid = bid,
            BidBy = bidBy,
            Doubled = doubled,
            CardPoints = cardPoints,
            IsMade = isMade,
            Counted = counted,
            BidCounted = bidCounted,
            Score = new TeamPoints(
                (counted.First * cardFactor) + (bidCounted.First * factor),
                (counted.Second * cardFactor) + (bidCounted.Second * factor)),
        };
    }

    /// <summary>
    /// The way to the score, line by line. After the card points, and their rounding if the settings ask for it, every line adds.
    /// </summary>
    public static IReadOnlyList<ScoreLine> LinesOf(RuleSet rules, RoundResult result)
    {
        TeamPoints written = new(Written(rules, result.CardPoints.First), Written(rules, result.CardPoints.Second));
        TeamPoints forfeited = result.Counted.Minus(written);
        TeamPoints doubled = result.Score.Minus(result.Counted).Minus(result.BidCounted);
        List<ScoreLine> lines = [new(ScoreLineKind.CardPoints, result.CardPoints)];

        if (rules.Counting == Counting.Tens)
        {
            lines.Add(new(ScoreLineKind.InTens, written));
        }

        if (forfeited != default)
        {
            lines.Add(new(ScoreLineKind.Forfeited, forfeited));
        }

        lines.Add(new(ScoreLineKind.Bid, result.BidCounted));

        if (doubled != default)
        {
            lines.Add(new(ScoreLineKind.Doubled, doubled));
        }

        return lines;
    }

    // Who loses the round may lose the card points as well.
    private static TeamPoints CountedOf(RuleSet rules, Team bidders, Doubling doubled, TeamPoints cardPoints, bool isMade)
    {
        bool biddersCount = isMade || rules.BiddersKeepPointsWhenFailed;
        bool othersCount = !isMade || doubled != Doubling.SidiAndBarrani || rules.OthersKeepPointsAfterBarrani;

        return TeamPoints.For(
            bidders,
            biddersCount ? Written(rules, cardPoints.Of(bidders)) : 0,
            othersCount ? Written(rules, cardPoints.Of(bidders.Other)) : 0);
    }
}
