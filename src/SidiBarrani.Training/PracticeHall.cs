using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Training;

/// <summary>Thousands of tables that bid at the same time, so that the networks can answer thousands of questions at once.</summary>
/// <param name="tables">How many tables; the rounds that only find out what another call would have brought come on top.</param>
/// <param name="newRound">Which rules, which score, and who sits where: the learner, or one of the partners by number.</param>
/// <param name="isLearning">Whether the learner also finds out what other calls would have brought.</param>
public sealed class PracticeHall(int tables, Func<Random, (RuleSet Rules, TeamPoints Score, int[] Seats)> newRound, bool isLearning)
{
    private PracticeRound[] rounds = [];

    /// <summary>The rounds that ended at the tables, until somebody takes them away.</summary>
    public List<PracticeRound> Finished { get; } = [];

    /// <summary>Lets everybody answer who is asked. Returns what the learner can learn from now.</summary>
    /// <param name="valuesOf">What somebody expects of every call, for all their sights at once.</param>
    /// <param name="curiosity">How often somebody makes any call instead of the best one.</param>
    public List<Memory> Step(Func<int, IReadOnlyList<short[]>, float[]> valuesOf, double curiosity)
    {
        bool[] goesOn = new bool[rounds.Length];
        IReadOnlyList<Memory>[] settled = new IReadOnlyList<Memory>[rounds.Length];
        Parallel.For(0, rounds.Length, i =>
        {
            goesOn[i] = rounds[i].GoOn();
            settled[i] = goesOn[i] ? [] : rounds[i].Settle();
        });
        Finished.AddRange(rounds.Where((round, i) => !goesOn[i] && round.IsMain));
        PracticeRound[] open = [.. rounds.Where((_, i) => goesOn[i])];
        PracticeRound?[] branches = new PracticeRound?[open.Length];

        foreach (IGrouping<int, int> asked in Enumerable.Range(0, open.Length).GroupBy(i => open[i].WhoIsAsked))
        {
            int[] waiting = [.. asked];
            float[] values = valuesOf(asked.Key, [.. waiting.Select(i => open[i].Seen)]);
            Parallel.For(0, waiting.Length, i => branches[waiting[i]] = Say(open[waiting[i]], values.AsSpan(i * Network.Calls, Network.Calls), curiosity));
        }

        PracticeRound[] added = new PracticeRound[tables - open.Count(round => round.IsMain)];
        Parallel.For(0, added.Length, i => added[i] = NewRound(Random.Shared));
        rounds = [.. open, .. branches.OfType<PracticeRound>(), .. added];

        return [.. settled.SelectMany(memories => memories)];
    }

    // The best call, or now and then any. At the tables the learner always wants to know what another call would have brought.
    private PracticeRound? Say(PracticeRound round, ReadOnlySpan<float> values, double curiosity)
    {
        Random random = Random.Shared;
        (Answer best, Answer second) = BestOf(round.Allowed, values);
        Answer call = round.IsMain && random.NextDouble() < curiosity ? Explorer.Any(round.Allowed, random) : best;
        PracticeRound? branch = null;

        if (isLearning && round.IsMain && round.WhoIsAsked == PracticeRound.Learner)
        {
            // Mostly the close decisions, but often enough anything, so that nothing is ruled out for ever.
            branch = round.Branch(call, call != best ? best : random.Next(2) == 0 ? second : Explorer.Other(round.Allowed, best, random));
        }

        round.Round.Say(call);

        return branch;
    }

    private static (Answer Best, Answer Second) BestOf(IReadOnlyList<Answer> allowed, ReadOnlySpan<float> values)
    {
        Answer best = allowed[0];
        Answer second = allowed[1];
        float highest = float.MinValue;
        float next = float.MinValue;

        foreach (Answer answer in allowed)
        {
            float value = values[answer.Number - Card.Count];

            if (value > highest)
            {
                (second, next) = highest == float.MinValue ? (second, next) : (best, highest);
                (best, highest) = (answer, value);
            }
            else if (value > next)
            {
                (second, next) = (answer, value);
            }
        }

        return (best, second == best ? allowed.First(answer => answer != best) : second);
    }

    private PracticeRound NewRound(Random random)
    {
        (RuleSet rules, TeamPoints score, int[] seats) = newRound(random);
        PracticeDeal deal = new(Deal.Shuffled(random).Hands);

        return new PracticeRound(new Playout(rules, score, new Seat(random.Next(Seat.Count)), deal.Hands), deal, seats, []) { IsMain = true };
    }
}
