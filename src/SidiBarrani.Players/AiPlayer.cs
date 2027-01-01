using System;
using System.IO;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Players;

/// <summary>Makes the player that fits the settings of an AI.</summary>
public static class AiPlayer
{
    /// <summary>How it was trained and how good it is: Networks/bidding.md.</summary>
    public static Network Bidding { get; } = Shipped("bidding.network");

    /// <summary>The same for the cards: Networks/cards.md.</summary>
    public static Network Cards { get; } = Shipped("cards.network");

    /// <param name="settings">How it plays.</param>
    /// <param name="longest">How long it may think.</param>
    /// <param name="random">Where its guesses come from.</param>
    public static IPlayer For(AiSettings settings, TimeSpan longest, Random random) =>
        new ThinkingPlayer(Bidding, Cards, settings, longest, workers: Math.Max(1, Environment.ProcessorCount / 2), random);

    private static Network Shipped(string name)
    {
        using Stream file = typeof(AiPlayer).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The network {name} is missing.");

        return Network.Read(file);
    }
}
