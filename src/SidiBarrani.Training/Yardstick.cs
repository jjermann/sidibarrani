using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;

namespace SidiBarrani.Training;

/// <summary>
/// Situations from real rounds in which it matters which card is played, with what every card would bring if all hands lay open. How much
/// a player loses there against the best card shows how well it plays, without playing a whole round. Nobody can lose nothing: the best
/// card often depends on hands that nobody at the table sees.
/// </summary>
public sealed class Yardstick
{
    // Rounds between players who think little are real enough, and there are many of them.
    private static readonly AiSettings Quick = new() { Guesses = 16 };

    private readonly IReadOnlyList<Situation> situations;

    private Yardstick(IReadOnlyList<Situation> situations)
    {
        this.situations = situations;
    }

    public int Count => situations.Count;

    public static Yardstick Read(string file) => new([.. File.ReadLines(file).AsParallel().AsOrdered().Select(Situation.Parse)]);

    /// <summary>Adds situations to a file until time is up, one from each round, with so many cards in hand.</summary>
    public static void Make(string file, int cards, CancellationToken timeIsUp)
    {
        Lock gate = new();
        Parallel.For(0, Environment.ProcessorCount, _ =>
        {
            PerfectPlay perfect = new(tableBits: 21);
            IPlayer player = AiPlayer.For(Quick, Random.Shared, workers: 1);

            while (!timeIsUp.IsCancellationRequested)
            {
                if (Situation.Find(player, cards, perfect) is { } situation)
                {
                    lock (gate)
                    {
                        File.AppendAllLines(file, [situation.ToString()]);
                    }
                }
            }
        });
    }

    /// <summary>The card points a player loses on average with one card.</summary>
    public double LossOf(Func<IPlayer> player)
    {
        using ThreadLocal<IPlayer> own = new(player);
        double[] losses = new double[Count];
        Parallel.For(0, Count, i => losses[i] = situations[i].LossOf(own.Value!.Decide(situations[i].View).Card!.Value));

        return losses.Average();
    }

    private sealed record Situation(GameState Game, IReadOnlyList<int> Worths)
    {
        public GameView View { get; } = GameView.Of(Game, Game.Round.Asked);

        // One line: the hands as they were dealt, who opened, every answer, and the worth of each allowed card.
        public static Situation Parse(string line)
        {
            string[] parts = line.Split(';');
            Deal deal = Deal.FromPack(
                [.. parts[0].Split(',').SelectMany(bits => new CardSet(ulong.Parse(bits, CultureInfo.InvariantCulture)).ToList())]);
            GameState game = GameState.Start(RuleSet.House, deal, new Seat(Number(parts[1])));

            foreach (int[] step in parts[2].Split(',').Select(step => (int[])[.. step.Split(':').Select(Number)]))
            {
                game = game.With(new Seat(step[0]), new Answer(step[1]));
            }

            return new Situation(game, [.. parts[3].Split(',').Select(Number)]);
        }

        // Plays a round up to a decision with so many cards in hand; null if it does not matter which card is played there.
        public static Situation? Find(IPlayer player, int cards, PerfectPlay perfect)
        {
            GameState game = GameState.Start(RuleSet.House, Deal.Shuffled(Random.Shared), new Seat(Random.Shared.Next(Seat.Count)));
            int place = Random.Shared.Next(Seat.Count);

            while (!game.Round.IsOver && !(game.Round.Bidding.IsOver && game.Round.Play.CardsInTrick == place
                       && game.Round.HandOf(game.Round.Asked).Count == cards))
            {
                game = game.With(game.Round.Asked, player.Decide(GameView.Of(game, game.Round.Asked)));
            }

            if (game.Round.IsOver)
            {
                return null;
            }

            Seat own = game.Round.Asked;
            perfect.Forget();
            int[] worths = [.. game.Round.AllowedFor(own).Select(answer =>
            {
                CardPlay play = game.Round.Play;
                play.Play(answer.Card!.Value);
                int points = perfect.PointsOfFirst(play);

                return own.Team == Team.First ? points : CardValues.AllPoints - points;
            })];

            return worths.Max() > worths.Min() ? new Situation(game, worths) : null;
        }

        public double LossOf(Card card) => Worths.Max() - Worths[View.Allowed.ToList().IndexOf(Answer.Play(card))];

        public override string ToString() => string.Join(
            ';',
            string.Join(',', Game.Round.Deal.Hands.Select(hand => hand.Bits)),
            Game.Round.Opener,
            string.Join(',', Game.Round.Steps.Select(step => $"{step.Seat}:{step.Answer.Number}")),
            string.Join(',', Worths));

        private static int Number(string text) => int.Parse(text, CultureInfo.InvariantCulture);
    }
}
