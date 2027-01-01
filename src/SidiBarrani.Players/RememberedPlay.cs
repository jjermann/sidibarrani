using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Players;

/// <summary>
/// The tricks as a good player remembers them: beside the play itself every card with who played it when and how, and what each seat has
/// shown not to hold. A plain value like <see cref="CardPlay"/>: assigning it makes an independent copy, and playing on costs next to
/// nothing.
/// </summary>
public struct RememberedPlay(CardPlay play)
{
    private CardPlay play = play;
    private Sequence cards;
    private Shown missing;

    [UnscopedRef]
    public readonly ref readonly CardPlay Play => ref play;

    public int Count { get; private set; }

    /// <summary>All cards that were played, those on the table too.</summary>
    public CardSet Gone { get; private set; }

    public readonly PlayedCard this[int index] => cards[index];

    /// <summary>
    /// The cards a seat cannot hold, because it did not follow suit. A trump on another suit tells nothing: it is always allowed.
    /// </summary>
    public readonly CardSet MissingAt(Seat seat) => missing[seat.Number];

    /// <summary>Replaces the hands that a player cannot see by a guess.</summary>
    public void Assume(Seat seat, CardSet hand) => play.Assume(seat, hand);

    public void Add(Card card)
    {
        Seat seat = play.Turn;
        Manner manner = play.CardsInTrick == 0 ? Manner.Led
            : card.Suit == play.Led ? Manner.Followed
            : play.Type.IsTrump(card) ? Manner.Trumped
            : Manner.Discarded;

        missing[seat.Number] = missing[seat.Number].Union(ShownBy(card, manner));
        cards[Count++] = new PlayedCard((byte)card.Number, (byte)seat.Number, manner, (byte)play.Tricks);
        Gone = Gone.With(card);
        play.Play(card);
    }

    // What somebody cannot hold who plays this card. Nobody has to give away the jack of trump; and a trump below another one is mostly only
    // allowed to those who have nothing else.
    private readonly CardSet ShownBy(Card card, Manner manner)
    {
        CardSet led = CardSet.AllOf(play.Led);
        bool isUnder = manner == Manner.Trumped && play.Type.IsTrump(play.Best) && !play.Beats(card);

        return manner == Manner.Discarded ? play.Type.HasTrump && play.Led == (Suit)play.Type ? led.Without(Card.Of(play.Led, Rank.Jack)) : led
            : !isUnder || play.Rules.Undertrumping == Undertrumping.Always ? CardSet.Empty
            : play.Rules.Undertrumping == Undertrumping.WithoutLedSuit ? led
            : CardSet.Full.Except(CardSet.AllOf(card.Suit));
    }

    [InlineArray(Card.Count)]
    private struct Sequence
    {
        private PlayedCard first;
    }

    [InlineArray(Seat.Count)]
    private struct Shown
    {
        private CardSet first;
    }
}
