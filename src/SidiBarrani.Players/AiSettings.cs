using System.Text.Json.Serialization;

namespace SidiBarrani.Players;

/// <summary>
/// How an AI plays. These settings are its difficulty; a level in the app is only a name for a combination. By default it plays as well as
/// it can.
/// </summary>
public sealed record AiSettings
{
    public static readonly AiSettings Default = new();

    /// <summary>
    /// How often it guesses the hidden cards before it answers, and lets each guess go on to its end. Without any it answers at first
    /// sight.
    /// </summary>
    public int Guesses { get; init; } = 320;

    /// <summary>
    /// How easily an answer slips out that is not the best: one that is worse by so much still comes a third as often as the best. One
    /// would be the difference between winning and losing a round.
    /// </summary>
    public double Carelessness { get; init; }

    [JsonIgnore]
    public bool IsValid => Guesses is >= 0 and <= 1000 && Carelessness is >= 0 and <= 1;
}
