using System;
using System.Collections.Generic;
using System.Linq;

namespace SidiBarrani.Game.Cards;

/// <summary>Which seat got which nine cards. Chance comes from outside, so that every game can be repeated.</summary>
public sealed record Deal
{
    private const int CardsPerSeat = 9;

    private Deal(IReadOnlyList<CardSet> hands)
    {
        Hands = hands;
    }

    public IReadOnlyList<CardSet> Hands { get; }

    /// <summary>Deals a shuffled pack: the first nine cards to seat 0, the next nine to seat 1, and so on.</summary>
    public static Deal FromPack(IReadOnlyList<Card> pack)
    {
        if (pack.Count != Card.Count || CardSet.Of(pack) != CardSet.Full)
        {
            throw new ArgumentException("A pack holds each of the 36 cards once.", nameof(pack));
        }

        return new Deal([.. pack.Chunk(CardsPerSeat).Select(CardSet.Of)]);
    }

    public static Deal Shuffled(Random random)
    {
        Card[] pack = [.. CardSet.Full.ToList()];
        random.Shuffle(pack);

        return FromPack(pack);
    }
}
