using System;
using System.Linq;
using System.Threading.Tasks;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;

namespace SidiBarrani.Training;

/// <summary>Compares two players fairly: every deal is played twice, with the teams swapped, so that luck cancels out.</summary>
public static class Arena
{
    private const double Ten = 10;

    /// <summary>What <paramref name="one"/> writes down more per round than <paramref name="other"/>, in tens, with the margin of a 95 % confidence.</summary>
    public static (double Difference, double Margin) Compare(RuleSet rules, int deals, Func<Random, IPlayer> one, Func<Random, IPlayer> other)
    {
        double[] differences = new double[deals];
        double unit = rules.Counting == Counting.Tens ? 1 : Ten;

        Parallel.For(0, deals, deal =>
        {
            TeamPoints there = Play(rules, deal, one, other);
            TeamPoints back = Play(rules, deal, other, one);
            differences[deal] = (there.First - there.Second + back.Second - back.First) / (2 * unit);
        });

        double average = differences.Average();
        double variance = differences.Sum(difference => Math.Pow(difference - average, 2)) / (deals - 1);

        return (average, 1.96 * Math.Sqrt(variance / deals));
    }

    private static TeamPoints Play(RuleSet rules, int deal, Func<Random, IPlayer> first, Func<Random, IPlayer> second)
    {
        Random random = new(deal);
        IPlayer[] players = [first(random), second(random)];
        GameState game = GameState.Start(rules, Deal.Shuffled(new Random(-deal - 1)), new Seat(deal % Seat.Count));

        while (!game.Round.IsOver)
        {
            Seat seat = game.Round.Asked;
            game = game.With(seat, players[(int)seat.Team].Decide(GameView.Of(game, seat)));
        }

        return game.Round.Result?.Score ?? default;
    }
}
