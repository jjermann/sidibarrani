using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Training;

/// <summary>
/// Thousands of tables that bid and play at the same time, so that the networks can answer thousands of questions at once.
/// </summary>
/// <param name="tables">How many tables; the rounds that only find out what an answer would bring come on top.</param>
/// <param name="newRound">What is played next where a round has ended, or null if there is nothing left.</param>
public sealed class PracticeHall(int tables, Func<PracticeRound?> newRound)
{
    private static readonly ThreadLocal<Sight> Eyes = new(() => new Sight());

    private readonly SightBuffer sights = new();
    private PracticeRound[] rounds = [];

    /// <summary>The rounds that ended at the tables, until somebody takes them away.</summary>
    public List<PracticeRound> Finished { get; } = [];

    public bool IsEmpty => rounds.Length == 0;

    /// <summary>Lets everybody answer who has a choice. Returns the questions of the learner whose outcome is known now.</summary>
    /// <param name="brainOf">Who sits at the tables.</param>
    /// <param name="curiosity">How often something is tried out, and how often the learner asks.</param>
    public List<Memory> Step(Func<int, IBrain> brainOf, Curiosity curiosity)
    {
        FillTables();
        bool[] goesOn = new bool[rounds.Length];
        Memory?[] settled = new Memory?[rounds.Length];
        Parallel.For(0, rounds.Length, i =>
        {
            goesOn[i] = rounds[i].GoOn();
            settled[i] = goesOn[i] ? null : rounds[i].Settle();
        });
        Finished.AddRange(rounds.Where((round, i) => !goesOn[i] && round.IsMain));
        PracticeRound[] open = [.. rounds.Where((_, i) => goesOn[i])];
        List<PracticeRound[]> added = [];

        foreach (IGrouping<(int Who, bool IsBidding), PracticeRound> asked in open
                     .GroupBy(round => (round.WhoIsAsked, round.Round.IsBidding)))
        {
            added.AddRange(Answer([.. asked], brainOf(asked.Key.Who), asked.Key.IsBidding, curiosity));
        }

        rounds = [.. open, .. added.SelectMany(begun => begun)];

        return [.. settled.OfType<Memory>()];
    }

    private void FillTables()
    {
        int missing = tables - rounds.Count(round => round.IsMain);

        if (missing > 0)
        {
            rounds = [.. rounds, .. Enumerable.Range(0, missing).Select(_ => newRound()).OfType<PracticeRound>()];
        }
    }

    // Returns the rounds that begin because the learner wants to know something.
    private IEnumerable<PracticeRound[]> Answer(PracticeRound[] asked, IBrain brain, bool isBidding, Curiosity curiosity)
    {
        double share = isBidding ? curiosity.AsksAboutCalls : curiosity.AsksAboutCards;
        double tries = curiosity.Tries;
        PracticeRound[]?[] added = new PracticeRound[]?[asked.Length];
        short[]?[] seen = new short[]?[asked.Length];
        sights.Begin(asked.Length);
        Parallel.For(0, asked.Length, i =>
        {
            PracticeRound round = asked[i];
            Eyes.Value!.Look(round.Round);
            sights.Put(i, Eyes.Value!);
            bool asks = round.IsMain && round.WhoIsAsked == PracticeRound.Learner && Random.Shared.NextDouble() < share;
            seen[i] = asks ? Eyes.Value!.Packed() : null;
        });
        sights.Close();

        if (isBidding)
        {
            float[] values = brain.ValuesOfCalls(asked, sights);
            Parallel.For(0, asked.Length, i =>
            {
                Random random = Random.Shared;
                PracticeRound round = asked[i];
                (Answer best, Answer second) = BestOf(round.Calls, values.AsSpan(i * Network.Calls, Network.Calls));

                // Mostly the close decisions, but often enough anything, so that nothing is ruled out for ever.
                added[i] = seen[i] is { } sight
                    ? round.AskAbout(sight, [best, random.Next(2) == 0 ? second : Explorer.Other(round.Calls, best, random)])
                    : null;
                round.Round.Say(round.IsMain && random.NextDouble() < tries ? Explorer.Any(round.Calls, random) : best);
            });
        }
        else
        {
            byte[] best = brain.BestCards(sights, [.. asked.Select(round => (long)round.Cards.Bits)]);
            Parallel.For(0, asked.Length, i =>
            {
                Random random = Random.Shared;
                PracticeRound round = asked[i];
                added[i] = seen[i] is { } sight ? round.AskAbout(sight, [.. round.Cards.ToList().Select(Game.Rounds.Answer.Play)]) : null;
                bool isTry = round.IsMain && random.NextDouble() < tries;
                round.Round.Say(Game.Rounds.Answer.Play(isTry ? round.Cards.At(random.Next(round.Cards.Count)) : new Card(best[i])));
            });
        }

        return added.OfType<PracticeRound[]>();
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
}
