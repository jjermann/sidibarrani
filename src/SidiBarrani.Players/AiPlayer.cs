using System;
using System.IO;
using SidiBarrani.Game.Rooms;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Players;

/// <summary>Makes the player that fits the settings of an AI.</summary>
public static class AiPlayer
{
    // How it was trained and how good it is: Networks/bidding.md.
    private static readonly Network Bidding = Shipped("bidding.network");

    public static IPlayer For(AiSettings settings, Random random)
    {
        SearchPlayer search = new(settings, random);

        return settings.BidsByNetwork ? new TrainedPlayer(Bidding, search) : search;
    }

    private static Network Shipped(string name)
    {
        using Stream file = typeof(AiPlayer).Assembly.GetManifestResourceStream(name) ?? throw new InvalidOperationException($"The network {name} is missing.");

        return Network.Read(file);
    }
}
