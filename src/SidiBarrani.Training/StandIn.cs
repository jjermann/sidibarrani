using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rooms;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Training;

/// <summary>
/// The search is far too slow to take part in millions of rounds. So a network learns to bid like it: the first partner of
/// every training, one whose bids mean what they say. Without it a network only learns to understand itself.
/// </summary>
public static class StandIn
{
    private const int Width = 256;
    private const int OneOddAnswerIn = 6;
    private const double ShareForWatching = 0.8;
    private const int RowsAtOnce = 65_536;

    public static void Train(string file, TimeSpan time)
    {
        Stopwatch clock = Stopwatch.StartNew();
        List<Example> examples = Watch(time * ShareForWatching);
        List<Example> unseen = examples[..(examples.Count / 20)];
        using LearningNetwork network = LearningNetwork.New(Width);

        while (clock.Elapsed < time)
        {
            Example[] some = [.. Random.Shared.GetItems(examples[unseen.Count..].ToArray(), RowsAtOnce)];
            network.Imitate(SightsOf(some), [.. some.Select(example => (long)example.Answer.Number)], ForbiddenOf(some));
        }

        network.Save(file);
        Console.WriteLine($"{examples.Count:N0} answers of the search; in situations it has not seen, the stand-in gives the same one in {100 * Agreement(network, unseen):0} %.");
    }

    // The search bids against itself. Now and then somebody says something odd, so that odd situations are learned as well.
    private static List<Example> Watch(TimeSpan time)
    {
        Stopwatch clock = Stopwatch.StartNew();
        ConcurrentBag<Example> examples = [];

        Parallel.For(0, Environment.ProcessorCount, _ =>
        {
            Random random = new();
            SearchPlayer search = new(AiSettings.Default, random);

            while (clock.Elapsed < time)
            {
                GameState game = GameState.Start(SomeRules.Pick(random), Deal.Shuffled(random), new Seat(random.Next(Seat.Count)));

                while (!game.Round.Bidding.IsOver)
                {
                    GameView view = GameView.Of(game, game.Round.Asked);
                    Answer answer = search.Decide(view);
                    examples.Add(new Example(BiddingSight.Of(view), view.Allowed, answer));
                    game = game.With(game.Round.Asked, random.Next(OneOddAnswerIn) == 0 ? Explorer.Any(view, random) : answer);
                }
            }
        });

        return [.. examples];
    }

    private static double Agreement(LearningNetwork network, List<Example> examples)
    {
        float[] values = network.Values(SightsOf(examples));

        return examples.Select((example, row) => example.Allowed.MaxBy(answer => values[(row * Answer.Count) + answer.Number]) == example.Answer ? 1.0 : 0).Average();
    }

    private static float[] SightsOf(IEnumerable<Example> examples) => [.. examples.SelectMany(example => example.Sight)];

    private static bool[] ForbiddenOf(Example[] examples)
    {
        bool[] forbidden = new bool[examples.Length * Answer.Count];
        Array.Fill(forbidden, true);

        for (int row = 0; row < examples.Length; row++)
        {
            foreach (Answer answer in examples[row].Allowed)
            {
                forbidden[(row * Answer.Count) + answer.Number] = false;
            }
        }

        return forbidden;
    }

    private sealed record Example(float[] Sight, IReadOnlyList<Answer> Allowed, Answer Answer);
}
