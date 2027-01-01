using System;
using System.Collections.Generic;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Training;

/// <summary>Tries something out while learning.</summary>
public static class Explorer
{
    private const int MostStepsUp = 14;

    /// <summary>
    /// Any of the allowed answers, but no absurd bids all the time: a third of the calls are no bid, and high bids are rare.
    /// </summary>
    public static Answer Any(IReadOnlyList<Answer> allowed, Random random)
    {
        int others = 0;

        while (others < allowed.Count && allowed[others].Kind != AnswerKind.Bid)
        {
            others++;
        }

        // The bids come last, from low to high.
        if (others == allowed.Count || random.Next(3) == 0)
        {
            return allowed[random.Next(others)];
        }

        int stepsUp = 0;

        while (stepsUp < MostStepsUp && random.Next(2) == 0)
        {
            stepsUp++;
        }

        return allowed[Math.Min(allowed.Count - 1, others + (stepsUp * GameTypes.Count) + random.Next(GameTypes.Count))];
    }

    /// <summary>Any answer but the given one.</summary>
    public static Answer Other(IReadOnlyList<Answer> allowed, Answer answer, Random random)
    {
        while (true)
        {
            Answer other = Any(allowed, random);

            if (other != answer)
            {
                return other;
            }
        }
    }
}
