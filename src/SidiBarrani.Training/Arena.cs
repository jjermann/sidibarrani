using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;

namespace SidiBarrani.Training;

/// <summary>
/// Lets two brains play against each other at first sight, two against two. Every deal is played twice with the sides exchanged, so the
/// luck of the cards cancels out. If both bid with the same network, only their cards count.
/// </summary>
public static class Arena
{
    private const int Tables = 8192;

    /// <summary>How the first brain does against the second, by the given rules and from 0 : 0.</summary>
    public static Standing Compare(IBrain one, IBrain other, RuleSet rules, int deals)
    {
        int[][] sides = [[PracticeRound.Learner, 0, PracticeRound.Learner, 0], [0, PracticeRound.Learner, 0, PracticeRound.Learner]];
        int first = Random.Shared.Next(int.MaxValue / 2);
        int begun = 0;
        PracticeHall hall = new(Tables, () =>
        {
            int number = begun++;
            Random random = new(first + (number / 2));

            return number >= 2 * deals
                ? null
                : new PracticeRound(
                    new Playout(rules, default, new Seat(random.Next(Seat.Count)), Deal.Shuffled(random).Hands),
                    sides[number % 2],
                    number / 2);
        });

        do
        {
            hall.Step(who => who == PracticeRound.Learner ? one : other, new Curiosity());
        }
        while (!hall.IsEmpty);

        double[] tens = [.. hall.Finished.GroupBy(round => round.Number).Select(both => both.Average(round => Lead(rules, round)))];
        double average = tens.Average();
        double spread = Math.Sqrt(tens.Average(ten => (ten - average) * (ten - average)));
        List<(RoundResult Result, Team Own)> results =
            [.. hall.Finished.Where(round => round.Round.Result is not null).Select(round => (round.Round.Result!, OwnTeam(round)))];

        return new Standing(
            average,
            1.96 * spread / Math.Sqrt(tens.Length),
            Percent(results.Where(round => round.Result.BidBy.Team == round.Own).Select(round => round.Result.IsMade)),
            Percent(results
                .Where(round => round.Result.BidBy.Team != round.Own && round.Result.Doubled != Doubling.None)
                .Select(round => !round.Result.IsMade)));
    }

    private static Team OwnTeam(PracticeRound round) => round.SitsAt(new Seat(0)) == PracticeRound.Learner ? Team.First : Team.Second;

    private static double Lead(RuleSet rules, PracticeRound round) =>
        round.Round.Result is { } result
            ? Scoring.InTens(rules, result.Score.Of(OwnTeam(round))) - Scoring.InTens(rules, result.Score.Of(OwnTeam(round).Other))
            : 0;

    private static double Percent(IEnumerable<bool> cases) => 100 * cases.Select(isSo => isSo ? 1.0 : 0).DefaultIfEmpty().Average();
}

/// <summary>How a brain does against another one.</summary>
/// <param name="Tens">What it writes down more per round, in tens.</param>
/// <param name="Margin">By how much that may be off, with 95 % confidence.</param>
/// <param name="BidsMade">How many of its bids are made, in percent.</param>
/// <param name="SidisRight">How many of its Sidis are right, in percent.</param>
public sealed record Standing(double Tens, double Margin, double BidsMade, double SidisRight)
{
    public override string ToString() => string.Create(
        CultureInfo.InvariantCulture,
        $"{Tens:+0.00;-0.00} ± {Margin:0.00} tens per round, bids made {BidsMade:0} %, Sidis right {SidisRight:0} %");
}
