using System;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Game.Rounds;

public enum AnswerKind
{
    Card,
    Pass,
    Nothing,
    Sidi,
    Barrani,
    Bid,
}

/// <summary>
/// Everything a player can ever say or play has one fixed number, whatever the settings are: a network always has the same
/// outputs, and a log is a list of small numbers. The blocks have gaps, so that a new call or a new game type moves nothing.
/// </summary>
public readonly record struct Answer(int Number)
{
    private const int FirstBid = 64;
    private const int BidsPerType = 32;

    // 40 to 155 in steps of 5, all points without all tricks, Match, General.
    private static readonly int[] BidPoints =
        [.. Enumerable.Range(0, 24).Select(step => 40 + (step * 5)), CardValues.AllPoints, RuleSet.MatchPoints, RuleSet.GeneralPoints];

    public static readonly int Count = FirstBid + (BidsPerType * GameTypes.Count);

    public static readonly Answer Pass = new(Cards.Card.Count);
    public static readonly Answer Nothing = new(Cards.Card.Count + 1);
    public static readonly Answer Sidi = new(Cards.Card.Count + 2);
    public static readonly Answer Barrani = new(Cards.Card.Count + 3);

    public AnswerKind Kind =>
        Number < Cards.Card.Count ? AnswerKind.Card
        : Number >= FirstBid ? AnswerKind.Bid
        : Number < Cards.Card.Count + 4 ? (AnswerKind)(Number - Cards.Card.Count + 1)
        : throw new InvalidOperationException($"There is no answer {Number}.");

    public Card? Card => Kind == AnswerKind.Card ? new Card(Number) : null;

    public Bid? Bid =>
        Kind == AnswerKind.Bid && (Number - FirstBid) % BidsPerType < BidPoints.Length
            ? new Bid(BidPoints[(Number - FirstBid) % BidsPerType], (GameType)((Number - FirstBid) / BidsPerType))
            : null;

    /// <summary>For a bid how high it is, from 0: the same for all game types.</summary>
    public int Height => (Number - FirstBid) % BidsPerType;

    public static Answer Play(Card card) => new(card.Number);

    public static Answer Say(Bid bid) => new(FirstBid + ((int)bid.Type * BidsPerType) + Array.IndexOf(BidPoints, bid.Points));

    public override string ToString() =>
        Card is { } card ? card.Code : Bid is { } bid ? $"{bid.Points} {bid.Type}" : Kind.ToString();
}
