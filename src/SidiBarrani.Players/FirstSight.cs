using System;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Players;

/// <summary>What a trained player makes of a round without thinking: one network knows the bidding, one the cards.</summary>
public sealed class FirstSight(Network bidding, Network cards)
{
    private readonly Look ofBidding = new(Fitting(bidding, Sight.OfSuit, Sight.OfTable));
    private readonly Look ofCards = new(Fitting(cards, Sight.OfSuitInTricks, Sight.OfTableInTricks));

    /// <summary>The answer that promises most to the seat that is asked.</summary>
    public Answer Best(Playout round) => (round.IsBidding ? ofBidding : ofCards).Best(round);

    /// <summary>What every answer promises, and who probably holds the hidden cards, as long as nobody looks at another round.</summary>
    public Look At(Playout round)
    {
        Look look = round.IsBidding ? ofBidding : ofCards;
        look.At(round);

        return look;
    }

    private static Network Fitting(Network network, int ofSuit, int ofTable) =>
        network.Suit.Inputs == ofSuit && network.Table.Inputs == ofTable
            ? network
            : throw new ArgumentException("This network was trained for other eyes: it has to be trained anew.", nameof(network));
}
