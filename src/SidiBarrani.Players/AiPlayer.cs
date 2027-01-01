using System;
using System.IO;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Players;

/// <summary>Makes the player that fits the settings of an AI.</summary>
public static class AiPlayer
{
    // Shorter than the shortest pause of an AI at the table: how long it thinks must not tell anything.
    private static readonly TimeSpan LongestThought = TimeSpan.FromSeconds(0.7);

    /// <summary>How it was trained and how good it is: Networks/bidding.md.</summary>
    public static Network Bidding { get; } = Shipped("bidding.network");

    /// <param name="settings">How it plays.</param>
    /// <param name="random">Where its guesses come from.</param>
    /// <param name="workers">How many guesses it follows at the same time; unless said otherwise it takes half of the processor.</param>
    public static IPlayer For(AiSettings settings, Random random, int? workers = null) =>
        new SearchPlayer(Bidding, settings.Guesses, LongestThought, workers ?? Math.Max(1, Environment.ProcessorCount / 2), random);

    private static Network Shipped(string name)
    {
        using Stream file = typeof(AiPlayer).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The network {name} is missing.");

        return Network.Read(file);
    }
}
