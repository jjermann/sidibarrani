using System.Text.Json.Serialization;

namespace SidiBarrani.Game.Rooms;

/// <summary>How an AI plays. These settings are its difficulty; a level in the app is only a name for a combination. By default it plays as well as it can.</summary>
public sealed record AiSettings
{
    public static readonly AiSettings Default = new();

    /// <summary>How many possible distributions of the hidden cards it tries before a card.</summary>
    public int DealsPerCard { get; init; } = 200;

    /// <summary>How well it remembers which suits the others no longer hold, in percent.</summary>
    public int Memory { get; init; } = 100;

    /// <summary>How often it takes a card that is nearly as good for the best one, in percent.</summary>
    public int Carelessness { get; init; }

    /// <summary>Whether it bids as a network has learned in millions of rounds, or by a few trial rounds.</summary>
    public bool BidsByNetwork { get; init; } = true;

    [JsonIgnore]
    public bool IsValid => DealsPerCard is >= 1 and <= 1000 && Memory is >= 0 and <= 100 && Carelessness is >= 0 and <= 100;
}
