using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Players;

/// <summary>Makes the player that fits the settings of an AI.</summary>
public static class AiPlayer
{
    // The other half of the processors is for the people, however many tables there are.
    private static readonly Workers Workers = new(Math.Max(1, Environment.ProcessorCount / 2));

    /// <summary>How it was trained and how good it is: Networks/bidding.md.</summary>
    public static Network Bidding { get; } = Shipped("bidding.network");

    /// <summary>The same for the cards: Networks/cards.md.</summary>
    public static Network Cards { get; } = Shipped("cards.network");

    /// <param name="settings">How it plays.</param>
    /// <param name="strangers">Where people play. The AIs have learned together, but with a person they have no agreements.</param>
    /// <param name="longest">How long it may think.</param>
    /// <param name="random">Where its guesses come from.</param>
    /// <param name="ct">Ends its thinking when nobody needs the answer any more.</param>
    public static IPlayer For(
        AiSettings settings,
        IReadOnlyList<Seat> strangers,
        TimeSpan longest,
        Random random,
        CancellationToken ct = default) =>
        new ThinkingPlayer(Bidding, Cards, settings, strangers, longest, Workers, random, ct);

    private static Network Shipped(string name)
    {
        using Stream file = typeof(AiPlayer).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The network {name} is missing.");

        return Network.Read(file);
    }
}
