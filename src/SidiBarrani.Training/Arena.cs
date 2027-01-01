using System;
using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Training;

/// <summary>
/// Lets two networks bid against each other at thousands of tables, two against two. The tricks are worked out, so only the bidding
/// counts.
/// </summary>
public static class Arena
{
    private const int Tables = 4096;

    /// <summary>How the first network does against the second, by the given rules and from 0 : 0.</summary>
    public static Standing Compare(LearningNetwork one, LearningNetwork other, RuleSet rules, int rounds)
    {
        int[][] sides = [[PracticeRound.Learner, 0, PracticeRound.Learner, 0], [0, PracticeRound.Learner, 0, PracticeRound.Learner]];
        PracticeHall hall = new(Tables, random => (rules, default, sides[random.Next(2)]), isLearning: false);

        while (hall.Finished.Count < rounds)
        {
            hall.Step((who, sights) => (who == PracticeRound.Learner ? one : other).Values(sights), curiosity: 0);
        }

        List<(RoundResult Result, Team Own)> results = [.. hall.Finished
            .Select(round => (Result: round.Result(), Own: round.SitsAt(new Seat(0)) == PracticeRound.Learner ? Team.First : Team.Second))
            .Where(round => round.Result is not null)
            .Select(round => (round.Result!, round.Own))];
        double[] tens = [.. results.Select(round => (double)Scoring.InTens(rules, round.Result.Score.Of(round.Own))
            - Scoring.InTens(rules, round.Result.Score.Of(round.Own.Other)))];
        double average = tens.Average();
        double spread = Math.Sqrt(tens.Average(ten => (ten - average) * (ten - average)));

        return new Standing(
            average,
            1.96 * spread / Math.Sqrt(tens.Length),
            Percent(results.Where(round => round.Result.BidBy.Team == round.Own).Select(round => round.Result.IsMade)),
            Percent(results
                .Where(round => round.Result.BidBy.Team != round.Own && round.Result.Doubled != Doubling.None)
                .Select(round => !round.Result.IsMade)));
    }

    private static double Percent(IEnumerable<bool> cases) => 100 * cases.Select(isSo => isSo ? 1.0 : 0).DefaultIfEmpty().Average();
}

/// <summary>How a network does against another one.</summary>
/// <param name="Tens">What it writes down more per round, in tens.</param>
/// <param name="Margin">By how much that may be off, with 95 % confidence.</param>
/// <param name="BidsMade">How many of its bids are made, in percent.</param>
/// <param name="SidisRight">How many of its Sidis are right, in percent.</param>
public sealed record Standing(double Tens, double Margin, double BidsMade, double SidisRight);
