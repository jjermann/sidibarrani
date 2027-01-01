using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace SidiBarrani.Game.Cards;

/// <summary>A set of cards as 36 bits: copying, joining and counting cost nothing, which thinking and training live on.</summary>
public readonly record struct CardSet(ulong Bits)
{
    private const ulong SuitBits = (1UL << Card.RanksPerSuit) - 1;

    public static readonly CardSet Empty;
    public static readonly CardSet Full = new((1UL << Card.Count) - 1);

    public int Count => BitOperations.PopCount(Bits);

    public bool IsEmpty => Bits == 0;

    public Card First => new(BitOperations.TrailingZeroCount(Bits));

    public static CardSet AllOf(Suit suit) => new(SuitBits << ((int)suit * Card.RanksPerSuit));

    public static CardSet Of(IEnumerable<Card> cards) => cards.Aggregate(Empty, (set, card) => set.With(card));

    public bool Contains(Card card) => (Bits & (1UL << card.Number)) != 0;

    public CardSet With(Card card) => new(Bits | (1UL << card.Number));

    public CardSet Without(Card card) => new(Bits & ~(1UL << card.Number));

    public CardSet Union(CardSet other) => new(Bits | other.Bits);

    public CardSet Except(CardSet other) => new(Bits & ~other.Bits);

    /// <summary>The cards that are in both.</summary>
    public CardSet Common(CardSet other) => new(Bits & other.Bits);

    public CardSet OfSuit(Suit suit) => new(Bits & AllOf(suit).Bits);

    /// <summary>The set without its first card: the way to walk through a set without allocating.</summary>
    public CardSet Rest() => new(Bits & (Bits - 1));

    public Card At(int index)
    {
        CardSet set = this;

        for (int i = 0; i < index; i++)
        {
            set = set.Rest();
        }

        return set.First;
    }

    public IReadOnlyList<Card> ToList()
    {
        List<Card> cards = new(Count);

        for (CardSet set = this; !set.IsEmpty; set = set.Rest())
        {
            cards.Add(set.First);
        }

        return cards;
    }

    public override string ToString() => string.Join(' ', ToList());
}
