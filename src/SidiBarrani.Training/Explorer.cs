using System;
using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Training;

/// <summary>How an answer is picked while learning.</summary>
public static class Explorer
{
    private const int MostStepsUp = 14;

    /// <summary>Any answer, but no absurd ones all the time: a third of them no bid, and high bids rarely.</summary>
    public static Answer Any(GameView view, Random random)
    {
        List<Answer> bids = [.. view.Allowed.Where(answer => answer.Bid is not null)];

        if (bids.Count == 0 || random.Next(3) == 0)
        {
            List<Answer> others = [.. view.Allowed.Where(answer => answer.Bid is null)];

            return others[random.Next(others.Count)];
        }

        int stepsUp = 0;

        while (stepsUp < MostStepsUp && random.Next(2) == 0)
        {
            stepsUp++;
        }

        return bids[Math.Min(bids.Count - 1, (stepsUp * GameTypes.Count) + random.Next(GameTypes.Count))];
    }

    /// <summary>The answer the network expects most of.</summary>
    public static Answer Best(GameView view, ReadOnlySpan<float> values)
    {
        Answer best = view.Allowed[0];

        foreach (Answer answer in view.Allowed)
        {
            best = values[answer.Number] > values[best.Number] ? answer : best;
        }

        return best;
    }

    /// <summary>Each answer as often as a stand-in holds it to be the one of the search.</summary>
    public static Answer Likely(GameView view, ReadOnlySpan<float> values, Random random)
    {
        // Adding a noise of this shape to each value and taking the highest picks in proportion to the exponentials.
        float[] noisy = values.ToArray();

        foreach (Answer answer in view.Allowed)
        {
            noisy[answer.Number] -= (float)Math.Log(-Math.Log(random.NextDouble() + double.Epsilon));
        }

        return Best(view, noisy);
    }
}
