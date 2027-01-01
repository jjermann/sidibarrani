using System.Linq;
using System.Text.Json.Serialization;

namespace SidiBarrani.Game.Cards;

/// <summary>One of the 36 cards, numbered by suit and rank.</summary>
[JsonConverter(typeof(CardJsonConverter))]
public readonly record struct Card(int Number)
{
    public const int Count = 36;
    public const int RanksPerSuit = 9;

    private static readonly string[] RankCodes = ["6", "7", "8", "9", "10", "jack", "queen", "king", "ace"];
    private static readonly string[] SuitCodes = ["hearts", "spades", "diamonds", "clubs"];

    public Suit Suit => (Suit)(Number / RanksPerSuit);

    public Rank Rank => (Rank)(Number % RanksPerSuit);

    /// <summary>The name of the card outside the game, also of its picture in a deck: <c>hearts-queen</c>.</summary>
    public string Code => $"{SuitCodes[Number / RanksPerSuit]}-{RankCodes[Number % RanksPerSuit]}";

    public static Card Of(Suit suit, Rank rank) => new(((int)suit * RanksPerSuit) + (int)rank);

    public static Card Parse(string code) =>
        Enumerable.Range(0, Count).Select(number => new Card(number)).Single(card => card.Code == code);

    public override string ToString() => Code;
}
