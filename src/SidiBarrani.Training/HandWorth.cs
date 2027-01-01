using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Training;

/// <summary>
/// What a hand is worth in a game type: the card points its team makes on average as long as nothing is known of the other hands. Added up
/// card by card, as somebody at a table could do it.
/// </summary>
/// <remarks>
/// The numbers are fitted to 800,000 rounds (least squares, rounded): on a random deal one seat bids a type and 50 to 110 points, the
/// others pass, and the network of cards.md plays all four hands. Where the type is the best one of a hand, its worth is right to within
/// three points on average; a single round ends some 24 points beside it, without trump 35.
/// </remarks>
public static class HandWorth
{
    // With the worst of hands there is still a partner.
    private const int AtWorst = 41;
    private const int AtWorstWithoutTrump = 54;

    // In a type that somebody else has bid: the good cards are mostly with the bidder.
    private const int BesideABidder = 65;
    private const int BesideABidderWithoutTrump = 73;

    // From six to ace.
    private static readonly int[] Trumps = [8, 8, 8, 20, 11, 34, 11, 11, 15];

    // All other cards, by how many cards in the hidden hands beat them: none, one, two and so on.
    private static readonly int[] BesideTrumps = [4, 1, 0, 0, 0, 0, 0, 0, 0];
    private static readonly int[] WithoutTrump = [12, 5, 3, 1, 1, 0, 0, 0, 0];

    public static int Of(CardSet hand, GameType type) =>
        (type.HasTrump ? AtWorst : AtWorstWithoutTrump) + hand.ToList().Sum(card => OfCard(card, hand, type));

    /// <summary>What a hand brings more, or less, than one usually has in a type that somebody else has bid.</summary>
    public static int BeyondUsual(CardSet hand, GameType type) =>
        Of(hand, type) - (type.HasTrump ? BesideABidder : BesideABidderWithoutTrump);

    /// <summary>
    /// Whether a hand takes all nine tricks, whoever holds the other cards: with enough of the highest trumps to draw all others, and
    /// beside them only cards that nobody beats.
    /// </summary>
    public static bool IsEverything(CardSet hand, GameType type)
    {
        CardSet trumps = type.HasTrump ? hand.OfSuit((Suit)type) : CardSet.Empty;
        int highest = trumps.ToList().Count(card => BeatenBy(card, hand, type) == 0);

        return highest >= Card.RanksPerSuit - trumps.Count && hand.Except(trumps).ToList().All(card => BeatenBy(card, hand, type) == 0);
    }

    /// <summary>
    /// Whether the others can hardly keep a hand from a trick: with the Puur, or with more trumps than there are higher ones outside;
    /// without trump with the highest card of two suits, or of one if the hand leads.
    /// </summary>
    /// <remarks>
    /// Of the Matches that the networks of the app bid, 98 of 100 fail against such a hand, and 39 against any other (house rules, 120,000
    /// deals at first sight). The highest cards beside the trumps do not count: even with three of them it is only 55, because one has to
    /// throw them away while the others play their trumps.
    /// </remarks>
    public static bool HasSureTrick(CardSet hand, GameType type, bool leads)
    {
        if (type.HasTrump)
        {
            CardSet trumps = hand.OfSuit((Suit)type);

            return trumps.ToList().Any(card => BeatenBy(card, hand, type) < trumps.Count);
        }

        int suits = hand.ToList().Where(card => BeatenBy(card, hand, type) == 0).DistinctBy(card => card.Suit).Count();

        return suits >= (leads ? 1 : 2);
    }

    private static int OfCard(Card card, CardSet hand, GameType type) =>
        type.IsTrump(card) ? Trumps[(int)card.Rank] : (type.HasTrump ? BesideTrumps : WithoutTrump)[BeatenBy(card, hand, type)];

    private static int BeatenBy(Card card, CardSet hand, GameType type) => CardValues.Stronger(type, card).Except(hand).Count;
}
