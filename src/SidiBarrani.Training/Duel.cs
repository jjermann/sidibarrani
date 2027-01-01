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

/// <summary>
/// Two whole players against each other, thinking and all, each deal twice with the sides exchanged, so that the luck of the cards cancels
/// out.
/// </summary>
public static class Duel
{
    // The rest is for whoever else works on this computer.
    private static readonly int Threads = Math.Max(1, Environment.ProcessorCount * 2 / 3);

    public static string Between(Func<Random, IPlayer> one, Func<Random, IPlayer> other, RuleSet rules, TimeSpan time)
    {
        Stopwatch clock = Stopwatch.StartNew();
        List<double> tens = [];
        List<double> points = [];
        int deals = -1;
        Thread[] all = [.. Enumerable.Range(0, Threads).Select(_ => new Thread(() =>
        {
            while (clock.Elapsed < time)
            {
                int seed = Interlocked.Increment(ref deals);
                GameState start = GameState.Start(rules, Deal.Shuffled(new Random(seed + 7_000_000)), new Seat(seed % Seat.Count));

                GameState there = Play(start, one(new Random(seed)), other(new Random(seed + 1)));
                GameState back = Play(start, other(new Random(seed + 2)), one(new Random(seed + 3)));

                lock (tens)
                {
                    tens.Add((Lead(rules, there) - Lead(rules, back)) / 2.0);
                    points.Add((there.Round.Play.Points.First - back.Round.Play.Points.First) / 2.0);
                }
            }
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

    private static GameState Play(GameState start, IPlayer first, IPlayer second)
    {
        GameState game = start;

        while (!game.Round.IsOver)
        {
            Seat seat = game.Round.Asked;
            game = game.With(seat, (seat.Team == Team.First ? first : second).Decide(GameView.Of(game, seat)));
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
