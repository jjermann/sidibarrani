using System;
using System.Collections.Generic;
using System.Threading;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players;
using SidiBarrani.Rooms;

namespace SidiBarrani.Tests;

/// <summary>Deals what a test wants. Its AIs do not think: they pass and play their first card, unless the test says otherwise.</summary>
public sealed class KnownDealer : IDealer
{
    public Deal Cards { get; init; } = Examples.SomeDeal();

    public Seat First { get; init; } = Examples.Anna;

    /// <summary>What an AI answers. It is told when nobody needs the answer any more.</summary>
    public Func<GameView, CancellationToken, Answer> Plays { get; init; } = (view, _) => view.Allowed[0];

    public Deal Deal() => Cards;

    public Seat FirstOpener() => First;

    public IPlayer PlayerFor(AiSettings settings, IReadOnlyList<Seat> strangers, TimeSpan longest, CancellationToken ct) =>
        new Player(view => Plays(view, ct));

    private sealed class Player(Func<GameView, Answer> plays) : IPlayer
    {
        public Answer Decide(GameView view) => plays(view);
    }
}
