using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Players;

/// <summary>
/// Bids from experience and thinks about the cards. The network has learned what every call brings, and what the calls of the others say about
/// their hands. Before a card, the player guesses the hidden hands many times in the light of the bids, sees for every guess how the round
/// ends after each card, and plays the one that does best on average.
/// </summary>
/// <param name="network">What it has learned about bidding.</param>
/// <param name="guesses">How many guesses at most.</param>
/// <param name="longest">How long it thinks at most; a slow computer then tries fewer guesses.</param>
/// <param name="workers">How many guesses are followed at the same time.</param>
/// <param name="random">Where the guesses come from.</param>
public sealed class SearchPlayer(Network network, int guesses, TimeSpan longest, int workers, Random random) : IPlayer
{
    // So many guesses are followed before cards that fall behind are given up.
    private const int Heat = 16;

    // So many standard errors behind the best one a card is given up.
    private const double ClearlyBehind = 2.5;

    // So many tricks before the end a guess is worked out exactly, half a millisecond each.
    private const int ExactTricks = 5;

    private Look Look { get; } = new(network);

    private Foresight[] Minds { get; } = [.. Enumerable.Range(0, workers).Select(_ => new Foresight(ExactTricks))];

    private Random Random { get; } = random;

    public Answer Decide(GameView view) =>
        view.Allowed.Count == 1 ? view.Allowed[0]
        : view.Question == Question.PlayCard ? ChooseCard(view)
        : Look.Best(Playout.Of(view));

    private Answer ChooseCard(GameView view)
    {
        Playout round = Playout.Of(view);
        Look.At(round, view.Seat);
        HiddenHands hidden = new(view, (card, seat) => Look.LikelihoodOf(card, seat.StepsAfter(view.Seat)));
        List<Candidate> candidates = [.. view.Allowed.Select(answer => new Candidate(answer.Card!.Value))];
        Stopwatch clock = Stopwatch.StartNew();
        int heat = Math.Min(Heat, guesses);

        for (int guessed = 0; guessed < guesses && candidates.Count > 1 && clock.Elapsed < longest; guessed += heat)
        {
            Playout[] worlds = [.. Enumerable.Range(0, heat).Select(_ => round.Assume(view.Seat, hidden.Guess(Random)))];
            candidates.ForEach(candidate => candidate.Gains.AddRange(new float[heat]));
            Parallel.For(0, Minds.Length, worker =>
            {
                for (int i = worker; i < heat && clock.Elapsed < longest; i += Minds.Length)
                {
                    Follow(worlds[i], candidates, guessed + i, Minds[worker], view.Seat.Team);
                }
            });
            Candidate best = candidates.MaxBy(candidate => candidate.Gains.Average())!;
            candidates.RemoveAll(candidate => candidate.IsClearlyBehind(best));
        }

        return Answer.Play(candidates.MaxBy(candidate => candidate.Gains.DefaultIfEmpty().Average())!.Card);
    }

    // Sees how one guess ends after every card. What was worked out for one card often helps with the next.
    private static void Follow(Playout world, IReadOnlyList<Candidate> candidates, int guess, Foresight foresight, Team team)
    {
        foresight.Forget();

        foreach (Candidate candidate in candidates)
        {
            CardPlay play = world.Play;
            play.Play(candidate.Card);
            candidate.Gains[guess] = world.GainOf(team, foresight.EndOf(play));
        }
    }

    /// <summary>A card with what it brought in every guess.</summary>
    private sealed record Candidate(Card Card)
    {
        public List<float> Gains { get; } = [];

        // Both were tried on the same guesses, so what counts is by how much they differ in each of them.
        public bool IsClearlyBehind(Candidate best)
        {
            double[] behind = [.. best.Gains.Zip(Gains, (its, own) => (double)its - own)];
            double average = behind.Average();
            double spread = Math.Sqrt(behind.Average(difference => (difference - average) * (difference - average)) / behind.Length);

            return best != this && average > ClearlyBehind * spread;
        }
    }
}
