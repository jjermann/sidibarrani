using System.Collections.Generic;
using System.Runtime.CompilerServices;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Game.Rounds;

/// <summary>
/// The nine tricks of a round. A plain value: assigning it makes an independent copy. Search and training play millions of
/// rounds with it, so this one file prefers speed over style.
/// </summary>
public struct CardPlay
{
    private const int CardsPerHand = 9;

    private Hands hands;
    private readonly RuleSet rules;
    private Card best;
    private Seat bestBy;
    private int trickPoints;

    public readonly RuleSet Rules => rules;

    /// <summary>The card that wins the trick as it lies.</summary>
    public readonly Card Best => best;

    /// <summary>What the cards on the table count.</summary>
    public readonly int PointsInTrick => trickPoints;

    public CardPlay(RuleSet rules, GameType type, IReadOnlyList<CardSet> dealt, Seat first)
    {
        this.rules = rules;
        Type = type;
        Leader = first;

        for (int seat = 0; seat < Seat.Count; seat++)
        {
            hands[seat] = dealt[seat];
        }
    }

    public GameType Type { get; }

    public Seat Leader { get; private set; }

    public Suit Led { get; private set; }

    public int CardsInTrick { get; private set; }

    public int Tricks { get; private set; }

    /// <summary>One bit for each seat that has won a trick.</summary>
    public int Winners { get; private set; }

    /// <summary>Card points so far, with the last trick but without Match or General.</summary>
    public TeamPoints Points { get; private set; }

    public readonly Outcome Outcome => new(Points, Winners);

    public readonly bool IsOver => Tricks == CardsPerHand;

    public readonly Seat Turn => new((Leader.Number + CardsInTrick) % Seat.Count);

    public readonly CardSet HandOf(Seat seat) => hands[seat.Number];

    /// <summary>Replaces the hands that a player cannot see by a guess.</summary>
    public void Assume(Seat seat, CardSet hand) => hands[seat.Number] = hand;

    public readonly CardSet Allowed()
    {
        CardSet hand = hands[Turn.Number];

        if (CardsInTrick == 0)
        {
            return hand;
        }

        CardSet led = hand.OfSuit(Led);

        if (!Type.HasTrump)
        {
            return led.IsEmpty ? hand : led;
        }

        Suit trump = (Suit)Type;

        if (Led == trump)
        {
            // Nobody has to give away the jack of trump, the Puur.
            return led.Without(Card.Of(trump, Rank.Jack)).IsEmpty ? hand : led;
        }

        CardSet trumps = hand.OfSuit(trump);
        CardSet allowedTrumps = trumps.Except(ForbiddenTrumps(hand, trumps, led));

        return led.IsEmpty ? hand.Except(trumps).Union(allowedTrumps) : led.Union(allowedTrumps);
    }

    public void Play(Card card)
    {
        Seat seat = Turn;
        hands[seat.Number] = hands[seat.Number].Without(card);

        if (CardsInTrick == 0)
        {
            Led = card.Suit;
        }

        if (CardsInTrick == 0 || Beats(card))
        {
            best = card;
            bestBy = seat;
        }

        trickPoints += CardValues.Points(Type, card, rules.ElevenInUndenufe);
        CardsInTrick++;

        if (CardsInTrick == Seat.Count)
        {
            EndTrick();
        }
    }

    public readonly bool Beats(Card card) =>
        (card.Suit == best.Suit || Type.IsTrump(card)) && CardValues.Strength(Type, card) > CardValues.Strength(Type, best);

    /// <summary>Who would win the trick as it lies.</summary>
    public readonly Seat BestBy => bestBy;

    private void EndTrick()
    {
        Tricks++;
        int points = trickPoints + (IsOver ? CardValues.LastTrick : 0);
        Points = Points.Plus(TeamPoints.For(bestBy.Team, points, 0));
        Winners |= 1 << bestBy.Number;
        Leader = bestBy;
        CardsInTrick = 0;
        trickPoints = 0;
    }

    private readonly CardSet ForbiddenTrumps(CardSet hand, CardSet trumps, CardSet led)
    {
        bool mayUndertrump = !Type.IsTrump(best)
            || hand == trumps
            || rules.Undertrumping == Undertrumping.Always
            || (rules.Undertrumping == Undertrumping.WithoutLedSuit && led.IsEmpty);

        if (mayUndertrump)
        {
            return CardSet.Empty;
        }

        CardSet lower = CardSet.Empty;

        for (CardSet rest = trumps; !rest.IsEmpty; rest = rest.Rest())
        {
            if (!Beats(rest.First))
            {
                lower = lower.With(rest.First);
            }
        }

        return lower;
    }

    [InlineArray(Seat.Count)]
    private struct Hands
    {
        private CardSet first;
    }
}
