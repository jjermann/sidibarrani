using System;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Players;

/// <summary>
/// How likely a team is to win the game from a score. That is what an AI plays for: far from the end it is nearly the same as writing
/// much, but close to it a few points can count more than a Match.
/// </summary>
public static class WinChance
{
    // Fitted to what the rounds of the trained network bring, worked out backwards from the target: off by one percent on average.
    private const double Steady = 20;
    private const double PerRoot = 4;

    // What the winners of a usual round write down more than the others, in tens.
    private const int UsualRound = 17;

    // When a game is nearly decided, a usual round changes next to nothing: then this much counts as one.
    private const double LeastUsual = 0.1;

    // Between answers that are worth the same more card points are better: who has lost a round still should not throw aces away.
    private const float TieBreak = 0.05f;

    /// <summary>The chance of a team that still needs so many tens when the others need so many.</summary>
    public static double Of(int own, int others) =>
        own <= 0 && others <= 0 ? 0.5
        : own <= 0 ? 1
        : others <= 0 ? 0
        : 1 / (1 + Math.Exp((own - others) / (Steady + (PerRoot * Math.Sqrt(Math.Min(own, others))))));

    /// <summary>How many tens a team still needs to win. A single missing point is still missing.</summary>
    public static int Missing(RuleSet rules, TeamPoints score, Team team)
    {
        int missing = Math.Max(0, Scoring.Written(rules, rules.Target) - score.Of(team));

        return rules.Counting == Counting.Tens ? missing : (missing + 9) / 10;
    }

    /// <summary>
    /// What a round changes for a team, from the score before it. One is the difference between winning and losing a usual round at that
    /// score, so that every round of a game counts the same for learning.
    /// </summary>
    public static float GainOf(RuleSet rules, TeamPoints before, RoundResult result, Team team)
    {
        TeamPoints score = before.Plus(result.Score);
        int own = Missing(rules, before, team);
        int others = Missing(rules, before, team.Other);
        double after = GameState.WinnerOf(rules, score, result.Winner) is { } winner
            ? winner == team ? 1 : 0
            : Of(Missing(rules, score, team), Missing(rules, score, team.Other));
        double usual = Math.Max(LeastUsual, Of(own - UsualRound, others) - Of(own, others - UsualRound));
        float share = (float)result.CardPoints.Of(team) / (result.CardPoints.First + result.CardPoints.Second);

        return (float)((after - Of(own, others)) / usual) + (TieBreak * (share - 0.5f));
    }
}
