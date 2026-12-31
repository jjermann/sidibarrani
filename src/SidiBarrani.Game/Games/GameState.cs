using System;
using System.Collections.Immutable;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Game.Games;

/// <summary>A whole game: round after round until a team has reached the target.</summary>
public sealed record GameState
{
    private const int MomentsPerRound = 100;

    private GameState(RuleSet rules, Round round)
    {
        Rules = rules;
        Round = round;
    }

    public RuleSet Rules { get; }

    public Round Round { get; private init; }

    public ImmutableList<Round> Finished { get; private init; } = [];

    /// <summary>In the unit in which the settings count.</summary>
    public TeamPoints Score { get; private init; }

    public Team? Winner { get; private init; }

    public int Target => TargetOf(Rules);

    /// <summary>The round is over and the next one needs cards.</summary>
    public bool NeedsDeal => Round.IsOver && Winner is null;

    /// <summary>
    /// Changes with every bid and every card, not with a pass: an answer belongs to the moment its player saw, so a Sidi can
    /// never hit a higher bid that arrived in between.
    /// </summary>
    public int Moment =>
        (Finished.Count * MomentsPerRound) + Round.Steps.Count(step => step.Answer.Kind is AnswerKind.Bid or AnswerKind.Card);

    /// <summary>Begins a game, or goes on from a score.</summary>
    public static GameState Start(RuleSet rules, Deal deal, Seat opener, TeamPoints score = default) =>
        rules.FirstProblem() is { } problem
            ? throw new ArgumentException($"The setting {problem} is not possible.", nameof(rules))
            : new GameState(rules, Round.Start(rules, deal, opener)) { Score = score };

    public GameState With(Seat seat, Answer answer)
    {
        Round round = Round.With(seat, answer);

        if (round.Result is not { } result)
        {
            return this with { Round = round };
        }

        TeamPoints score = Score.Plus(result.Score);

        return this with { Round = round, Score = score, Winner = WinnerOf(Rules, score, result.Winner) };
    }

    public GameState NextRound(Deal deal)
    {
        if (!NeedsDeal)
        {
            throw new InvalidOperationException("The round is not over, or the game is.");
        }

        bool sameOpener = Round.Bidding.Highest is null && Rules.NobodyBids == NobodyBids.SameSeatOpens;
        Seat opener = sameOpener ? Round.Opener : Round.Opener.Next;

        return this with { Finished = Finished.Add(Round), Round = Round.Start(Rules, deal, opener) };
    }

    /// <summary>Who has won with this score after a round won by <paramref name="last"/>, or null if the game goes on.</summary>
    public static Team? WinnerOf(RuleSet rules, TeamPoints score, Team last) =>
        (score.First >= TargetOf(rules), score.Second >= TargetOf(rules)) switch
        {
            (false, false) => null,
            (true, false) => Team.First,
            (false, true) => Team.Second,
            _ when rules.BothReachTarget == BothReachTarget.RoundWinner => last,
            _ => score.First == score.Second ? null : score.First > score.Second ? Team.First : Team.Second,
        };

    private static int TargetOf(RuleSet rules) => Scoring.Written(rules, rules.Target);
}
