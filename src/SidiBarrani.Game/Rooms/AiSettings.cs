using System.Text.Json.Serialization;

namespace SidiBarrani.Game.Rooms;

/// <summary>How an AI plays. These settings are its difficulty; a level in the app is only a name for a combination. By default it plays as well as it can.</summary>
public sealed record AiSettings
{
    public static readonly AiSettings Default = new();

    /// <summary>How often it guesses the hidden cards before an answer and sees how the round would end.</summary>
    public int Guesses { get; init; } = 320;

    [JsonIgnore]
    public bool IsValid => Guesses is >= 1 and <= 1000;
}
