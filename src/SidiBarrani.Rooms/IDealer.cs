using System;
using System.Collections.Generic;
using System.Threading;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players;

namespace SidiBarrani.Rooms;

/// <summary>
/// What a table cannot have by itself: chance, and somebody who plays for an AI. It comes from outside, like time, so a test can deal known
/// cards to a player that does what the test wants.
/// </summary>
public interface IDealer
{
    Deal Deal();

    /// <summary>Who speaks first in a new game.</summary>
    Seat FirstOpener();

    /// <inheritdoc cref="AiPlayer.For"/>
    IPlayer PlayerFor(AiSettings settings, IReadOnlyList<Seat> strangers, TimeSpan longest, CancellationToken ct);
}
