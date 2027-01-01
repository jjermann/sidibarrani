using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Threading;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;

namespace SidiBarrani.Training;

/// <summary>Makes somebody for the table of a duel, from who is a stranger there and where their guesses come from.</summary>
public delegate IPlayer PlayerMaker(IReadOnlyList<Seat> strangers, Random random);

/// <summary>
/// Two whole players against each other, thinking and all, two against two, or each of them with a partner of the same kind. Each deal is
/// played twice with the sides exchanged, so that the luck of the cards cancels out.
/// </summary>
public static class Duel
{
    // The rest is for whoever else works on this computer.
    private static readonly int Threads = Math.Max(1, Environment.ProcessorCount * 2 / 3);

    /// <summary>How the first player does against the second, from 0 : 0.</summary>
    /// <param name="one">The first.</param>
    /// <param name="other">The second.</param>
    /// <param name="rules">By which rules.</param>
    /// <param name="time">For how long new deals begin; each of them is played to its end.</param>
    /// <param name="partner">Who sits opposite each of the two; without one they sit opposite themselves.</param>
    /// <param name="strangers">Those among them who have no agreements with the others.</param>
    public static string Between(
        PlayerMaker one,
        PlayerMaker other,
        RuleSet rules,
        TimeSpan time,
        PlayerMaker? partner = null,
        IReadOnlyCollection<PlayerMaker>? strangers = null)
    {
        PlayerMaker[][] sides = [[one, other, partner ?? one, partner ?? other], [other, one, partner ?? other, partner ?? one]];
        Stopwatch clock = Stopwatch.StartNew();
        List<double> tens = [];
        List<double> points = [];
        int deals = -1;
        Thread[] all = [.. Enumerable.Range(0, Threads).Select(_ => new Thread(() =>
        {
            do
            {
                int seed = Interlocked.Increment(ref deals);
                GameState start = GameState.Start(rules, Deal.Shuffled(new Random(seed + 7_000_000)), new Seat(seed % Seat.Count));

                GameState there = Play(start, sides[0], strangers ?? [], seed);
                GameState back = Play(start, sides[1], strangers ?? [], seed + Seat.Count);

                lock (tens)
                {
                    tens.Add((Lead(rules, there) - Lead(rules, back)) / 2.0);
                    points.Add((there.Round.Play.Points.First - back.Round.Play.Points.First) / 2.0);
                }
            }
            while (clock.Elapsed < time);
        }))];
        Array.ForEach(all, thread => thread.Start());
        Array.ForEach(all, thread => thread.Join());
        (double average, double margin) = Of(tens);
        (double cardPoints, double cardMargin) = Of(points);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{average:+0.0;-0.0} ± {margin:0.0} tens per round, {cardPoints:+0.0;-0.0} ± {cardMargin:0.0} card points")
            + $" ({tens.Count} deals)";
    }

    private static GameState Play(GameState start, PlayerMaker[] seats, IReadOnlyCollection<PlayerMaker> strangers, int seed)
    {
        Seat[] whereStrangersSit = [.. Seat.All.Where(seat => strangers.Contains(seats[seat.Number]))];
        IPlayer[] players = [.. seats.Select((maker, seat) => maker(whereStrangersSit, new Random(seed + seat)))];
        GameState game = start;

        while (!game.Round.IsOver)
        {
            Seat seat = game.Round.Asked;
            game = game.With(seat, players[seat.Number].Decide(GameView.Of(game, seat)));
        }

        return game;
    }

    private static int Lead(RuleSet rules, GameState game) =>
        Scoring.InTens(rules, game.Score.First) - Scoring.InTens(rules, game.Score.Second);

    private static (double Average, double Margin) Of(List<double> numbers)
    {
        double average = numbers.Average();

        double variance = numbers.Sum(number => (number - average) * (number - average)) / Math.Max(1, numbers.Count - 1);

        return (average, 1.96 * Math.Sqrt(variance / numbers.Count));
    }
}
