using SidiBarrani.Game.Cards;

namespace SidiBarrani.Players;

/// <summary>How a card was played: what it says about the hand it comes from depends on that.</summary>
public enum Manner : byte
{
    Led,
    Followed,
    Trumped,
    Discarded,
}

/// <summary>A card that was played: by whom, how, and in which trick.</summary>
public readonly record struct PlayedCard(byte Number, byte Seat, Manner Manner, byte Trick)
{
    public Card Card => new(Number);
}
