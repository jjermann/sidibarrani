using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Rounds;

namespace SidiBarrani.Server.Rooms;

/// <summary>A round as it can be kept: the hands as they were dealt, who spoke first, and every answer with its seat.</summary>
public sealed record KeptRound(IReadOnlyList<ulong> Hands, Seat Opener, IReadOnlyList<int[]> Steps)
{
    public static KeptRound Of(Round round) => new(
        [.. round.Deal.Hands.Select(hand => hand.Bits)],
        round.Opener,
        [.. round.Steps.Select(step => (int[])[step.Seat.Number, step.Answer.Number])]);
}
