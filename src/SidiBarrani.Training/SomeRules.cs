using System;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Training;

/// <summary>Changing rules, so that one network serves every table: mostly those that are really played, the others at random.</summary>
public static class SomeRules
{
    public static RuleSet Pick(Random random) =>
        random.Next(10) switch
        {
            < 5 => RuleSet.House,
            < 7 => RuleSet.Published,
            _ => Any(random),
        };

    private static RuleSet Any(Random random)
    {
        RuleSet rules;

        do
        {
            rules = new RuleSet
            {
                LowestBid = OneOf(random, 40, 50, 60),
                BidStep = OneOf(random, 5, 10),
                NoTrumpGames = random.Next(4) > 0,
                Bid157 = IsSo(random),
                MatchBonus = random.Next(4) > 0,
                General = OneOf<General>(random),
                AfterPassing = OneOf<AfterPassing>(random),
                Doubling = OneOf<Doubling>(random),
                SidiChance = OneOf<SidiChance>(random),
                FirstCard = OneOf<FirstCard>(random),
                Undertrumping = OneOf<Undertrumping>(random),
                ElevenInUndenufe = OneOf<ElevenInUndenufe>(random),
                Counting = OneOf<Counting>(random),
                Multiplies = OneOf<Multiplies>(random),
                BiddersKeepPointsWhenFailed = IsSo(random),
                OthersKeepPointsAfterBarrani = IsSo(random),
                BothReachTarget = OneOf<BothReachTarget>(random),
            };
        }
        while (rules.FirstProblem() is not null);

        return rules;
    }

    private static bool IsSo(Random random) => random.Next(2) == 0;

    private static T OneOf<T>(Random random)
        where T : struct, Enum => OneOf(random, Enum.GetValues<T>());

    private static T OneOf<T>(Random random, params T[] choices) => choices[random.Next(choices.Length)];
}
