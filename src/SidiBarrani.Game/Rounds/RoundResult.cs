using SidiBarrani.Game.Rules;

namespace SidiBarrani.Game.Rounds;

/// <summary>How a round ended. <see cref="Bid"/> is null when nobody bid; then nothing is scored.</summary>
public sealed record RoundResult
{
    public required Bid? Bid { get; init; }

    public required Seat BidBy { get; init; }

    public required Doubling Doubled { get; init; }

    /// <summary>Card points, 257 for a Match and 500 for a General.</summary>
    public required TeamPoints CardPoints { get; init; }

    public required bool IsMade { get; init; }

    /// <summary>The card points that count for each team, written as the settings say, before any doubling.</summary>
    public required TeamPoints Counted { get; init; }

    /// <summary>The points of the bid, for the team that gets them, before any doubling.</summary>
    public required TeamPoints BidCounted { get; init; }

    /// <summary>What the teams write down, in the unit of <see cref="RuleSet.Counting"/>.</summary>
    public required TeamPoints Score { get; init; }

    public Team Winner => IsMade ? BidBy.Team : BidBy.Team.Other;
}
