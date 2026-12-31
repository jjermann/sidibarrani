using System.Collections.Generic;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;

namespace SidiBarrani.Game.Games;

/// <summary>The cards of one trick in playing order, beginning with the seat that led.</summary>
public sealed record Trick
{
    public required Seat Leader { get; init; }

    public required IReadOnlyList<Card> Cards { get; init; }

    /// <summary>Who wins the trick, or would win it as it lies.</summary>
    public required Seat? BestBy { get; init; }
}
