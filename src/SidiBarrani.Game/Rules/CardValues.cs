using System;
using System.Linq;
using SidiBarrani.Game.Cards;

namespace SidiBarrani.Game.Rules;

/// <summary>Strength and points of the cards, see the table in docs/rules.md.</summary>
public static class CardValues
{
    public const int LastTrick = 5;
    public const int AllPoints = 157;

    private const int TrumpStrength = 20;

    // From six to ace.
    private static readonly int[] TrumpOrder = [0, 1, 2, 7, 3, 8, 4, 5, 6];
    private static readonly int[] TrumpPoints = [0, 0, 0, 14, 10, 20, 3, 4, 11];
    private static readonly int[] PlainPoints = [0, 0, 0, 0, 10, 2, 3, 4, 11];
    private static readonly int[] ObenabePoints = [0, 0, 8, 0, 10, 2, 3, 4, 11];
    private static readonly int[] UndenufeSixPoints = [11, 0, 8, 0, 10, 2, 3, 4, 0];

    private static readonly byte[] Strengths = Table(StrengthOf);
    private static readonly CardSet[] StrongerCards =
        [.. GameTypes.All.SelectMany(type => Enumerable.Range(0, Card.Count).Select(number => StrongerThan(type, new Card(number))))];
    private static readonly byte[] PointsWithSix = Table((type, card) => PointsOf(type, card, ElevenInUndenufe.Six));
    private static readonly byte[] PointsWithAce = Table((type, card) => PointsOf(type, card, ElevenInUndenufe.Ace));

    public static int Strength(GameType type, Card card) => Strengths[((int)type * Card.Count) + card.Number];

    /// <summary>The cards of the same suit that beat a card.</summary>
    public static CardSet Stronger(GameType type, Card card) => StrongerCards[((int)type * Card.Count) + card.Number];

    public static int Points(GameType type, Card card, ElevenInUndenufe eleven) =>
        (eleven == ElevenInUndenufe.Six ? PointsWithSix : PointsWithAce)[((int)type * Card.Count) + card.Number];

    private static byte[] Table(Func<GameType, Card, int> value) =>
        [.. GameTypes.All.SelectMany(type => Enumerable.Range(0, Card.Count).Select(number => (byte)value(type, new Card(number))))];

    private static CardSet StrongerThan(GameType type, Card card) =>
        CardSet.Of(CardSet.AllOf(card.Suit).ToList().Where(other => Strength(type, other) > Strength(type, card)));

    private static int StrengthOf(GameType type, Card card) =>
        type.IsTrump(card) ? TrumpStrength + TrumpOrder[(int)card.Rank]
        : type == GameType.Undenufe ? (int)Rank.Ace - (int)card.Rank
        : (int)card.Rank;

    private static int PointsOf(GameType type, Card card, ElevenInUndenufe eleven)
    {
        int[] points = type switch
        {
            GameType.Obenabe => ObenabePoints,
            GameType.Undenufe => eleven == ElevenInUndenufe.Six ? UndenufeSixPoints : ObenabePoints,
            _ => type.IsTrump(card) ? TrumpPoints : PlainPoints,
        };

        return points[(int)card.Rank];
    }
}
