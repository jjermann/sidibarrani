using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Players;

/// <summary>
/// Thinks before it answers. At first sight it knows what every answer promises and who probably holds the hidden cards. Then it guesses
/// the hidden hands many times, lets each guess go on to the end of the round after every answer that is worth a thought, everybody at
/// first sight, and gives the answer that does best on average.
/// </summary>
/// <param name="bidding">What it has learned about bidding.</param>
/// <param name="cards">What it has learned about the cards.</param>
/// <param name="settings">How many guesses it makes, rounded up to whole heats, and how careless it is.</param>
/// <param name="strangers">Who has no agreements with the others.</param>
/// <param name="longest">How long it thinks at most, waiting for a worker included; when time is short it tries fewer guesses.</param>
/// <param name="workers">Who follows the guesses.</param>
/// <param name="random">Where the guesses come from.</param>
/// <param name="ct">Ends its thinking without an answer, because nobody needs one any more.</param>
public sealed class ThinkingPlayer(
    Network bidding,
    Network cards,
    AiSettings settings,
    IReadOnlyList<Seat> strangers,
    TimeSpan longest,
    Workers workers,
    Random random,
    CancellationToken ct = default) : IPlayer
{
    // So many guesses are followed before answers that fall behind are given up.
    private const int Heat = 32;

    // So many standard errors behind the best one an answer is given up.
    private const double ClearlyBehind = 2.5;

    // The first sight counts as much as so many guesses. Of a call more depends on luck than of a card.
    private const double SightOfCards = 16;
    private const double SightOfCalls = 200;

    // Of the calls only these are worth a thought: the best ones, and no further behind than this. One would be the difference between
    // winning and losing a round.
    private const int MostCalls = 4;
    private const float Doubtful = 0.3f;

    public Workers Workers { get; } = workers;

    private FirstSight[] Minds { get; } = [.. Enumerable.Range(0, workers.Count).Select(_ => new FirstSight(bidding, cards))];

    private Random Random { get; } = random;

    public Answer Decide(GameView view) => Think(view).Last()!.Value;

    public IEnumerable<Answer?> Think(GameView view)
    {
        if (view.Allowed.Count == 1)
        {
            yield return view.Allowed[0];
            yield break;
        }

        Stopwatch clock = Stopwatch.StartNew();
        Playout round = Playout.Of(view, strangers);
        Look look = Minds[0].At(round);
        List<Candidate> candidates = CandidatesIn(round, look);
        HiddenHands hidden = new(view.Seat, round.HandOf(view.Seat), round.Tricks, look.LikelihoodOf);
        int heat = Math.Min(Heat, settings.Guesses);

        // A worker who is alone gives way after every guess.
        int atOnce = Workers.Count == 1 ? 1 : heat;

        for (int guessed = 0; guessed < settings.Guesses && candidates.Count > 1 && clock.Elapsed < longest; guessed += heat)
        {
            Playout[] worlds = [.. Enumerable.Range(0, heat).Select(_ => round.Assume(view.Seat, hidden.Guess(Random)))];
            float[]?[] brought = new float[]?[heat];

            foreach (int[] some in Enumerable.Range(0, heat).Chunk(atOnce).TakeWhile(_ => clock.Elapsed < longest))
            {
                Workers.Share(
                    some.Length,
                    longest - clock.Elapsed,
                    (task, worker) => brought[some[task]] = GainsIn(worlds[some[task]], candidates, view.Seat.Team, Minds[worker]),
                    ct);

                yield return null;
            }

            // Time may have been over before the end of the heat.
            foreach (float[] gains in brought.OfType<float[]>())
            {
                candidates.Zip(gains).ToList().ForEach(each => each.First.Gains.Add(each.Second));
            }

            Candidate best = candidates.MaxBy(candidate => candidate.Worth)!;
            candidates.RemoveAll(candidate => candidate.IsClearlyBehind(best));
        }

        yield return candidates.MaxBy(candidate => candidate.Worth + (settings.Carelessness * Slip()))!.Answer;
    }

    private static List<Candidate> CandidatesIn(Playout round, Look look)
    {
        List<(Answer Answer, float Promise)> promises = [.. round.Allowed.Select(answer => (answer, look.ValueOf(answer)))];
        double weight = round.IsBidding ? SightOfCalls : SightOfCards;
        float highest = promises.Max(answer => answer.Promise);
        IEnumerable<(Answer Answer, float Promise)> chosen = round.IsBidding
            ? promises.Where(call => call.Promise > highest - Doubtful).OrderByDescending(call => call.Promise).Take(MostCalls)
            : promises;

        return [.. chosen.Select(answer => new Candidate(answer.Answer, answer.Promise, weight))];
    }

    // Added to everything there is to choose from, each thing comes up the less often the worse it is (Gumbel).
    private double Slip() => -Math.Log(-Math.Log(Random.NextDouble()));

    private static float[] GainsIn(Playout world, List<Candidate> candidates, Team team, FirstSight mind) =>
        [.. candidates.Select(candidate => Follow(world.Copy(), candidate.Answer, team, mind))];

    private static float Follow(Playout round, Answer answer, Team team, FirstSight mind)
    {
        round.Say(answer);

        while (!round.IsOver)
        {
            round.Say(mind.Best(round));
        }

        return round.GainOf(team);
    }

    /// <summary>An answer with what it promises at first sight, how much that counts, and what it brought in every guess.</summary>
    private sealed record Candidate(Answer Answer, float Promise, double Weight)
    {
        public List<float> Gains { get; } = [];

        public double Worth => ((Weight * Promise) + Gains.Sum(gain => (double)gain)) / (Weight + Gains.Count);

        // Both were tried on the same guesses, so what counts is by how much they differ in each of them.
        public bool IsClearlyBehind(Candidate best)
        {
            if (best == this || Gains.Count == 0)
            {
                return false;
            }

            double[] behind = [.. best.Gains.Zip(Gains, (its, own) => (double)its - own)];
            double average = behind.Average();
            double spread = Math.Sqrt(behind.Average(difference => (difference - average) * (difference - average)) / behind.Length);

            return average > ClearlyBehind * spread;
        }
    }
}
