using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Threading;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players;

namespace SidiBarrani.Rooms;

/// <summary>Cards that nobody can foresee, and AIs that think.</summary>
public sealed class Dealer : IDealer
{
    public Deal Deal()
    {
        Card[] pack = [.. CardSet.Full.ToList()];
        RandomNumberGenerator.Shuffle(pack.AsSpan());

        return Game.Cards.Deal.FromPack(pack);
    }

    public Seat FirstOpener() => new(RandomNumberGenerator.GetInt32(Seat.Count));

    public IPlayer PlayerFor(AiSettings settings, IReadOnlyList<Seat> strangers, TimeSpan longest, CancellationToken ct) =>
        AiPlayer.For(settings, strangers, longest, Random.Shared, ct);
}
