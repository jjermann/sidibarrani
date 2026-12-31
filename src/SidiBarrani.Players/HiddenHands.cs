using System;
using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Players;

/// <summary>What a seat can conclude about the cards it does not see, and guesses that fit it.</summary>
public sealed class HiddenHands
{
    private const int CardsPerHand = 9;
    private const int Attempts = 30;
    private const int GuessesToChooseFrom = 3;

    private readonly CardSet unseen;
    private readonly int[] room = new int[Seat.Count];
    private readonly CardSet[] possible = [CardSet.Full, CardSet.Full, CardSet.Full, CardSet.Full];
    private readonly Dictionary<Seat, GameType> namedTypes;

    public HiddenHands(GameView view, int memory, Random random)
    {
        IReadOnlyList<Trick> tricks = view.CurrentTrick is { } current ? [.. view.Tricks, current] : view.Tricks;
        unseen = CardSet.Full.Except(CardSet.Of(view.Hand)).Except(CardSet.Of(tricks.SelectMany(trick => trick.Cards)));
        namedTypes = view.Calls
            .Where(call => call.Answer.Bid is not null)
            .GroupBy(call => call.Seat)
            .ToDictionary(calls => calls.Key, calls => calls.Last().Answer.Bid!.Value.Type);

        foreach (Seat seat in Seat.All)
        {
            room[seat.Number] = seat == view.Seat
                ? 0
                : CardsPerHand - tricks.Count(trick => seat.StepsAfter(trick.Leader) < trick.Cards.Count);
        }

        if (view.HighestBid is not { } bid)
        {
            return;
        }

        foreach (Trick trick in tricks)
        {
            Seat seat = trick.Leader;

            foreach (Card card in trick.Cards)
            {
                if (random.Next(100) < memory)
                {
                    possible[seat.Number] = possible[seat.Number].Except(MissingAfter(bid.Type, trick.Cards[0].Suit, card));
                }

                seat = seat.Next;
            }
        }
    }

    /// <summary>Of a few possible distributions the one that fits the bids best: who names hearts probably has some.</summary>
    public CardSet[] Guess(Random random)
    {
        CardSet[] best = GuessOnce(random);

        for (int i = 1; i < GuessesToChooseFrom && namedTypes.Count > 0; i++)
        {
            CardSet[] other = GuessOnce(random);
            best = Fit(other) > Fit(best) ? other : best;
        }

        return best;
    }

    // Not following suit tells what is missing. A trump on another suit tells nothing: it is always allowed.
    private static CardSet MissingAfter(GameType type, Suit led, Card card) =>
        card.Suit == led || type.IsTrump(card) ? CardSet.Empty
        : type.HasTrump && led == (Suit)type ? CardSet.AllOf(led).Without(Card.Of(led, Rank.Jack))
        : CardSet.AllOf(led);

    private int Fit(CardSet[] hands) => namedTypes.Sum(named => HandValue.Of(named.Value, hands[named.Key.Number]));

    private CardSet[] GuessOnce(Random random)
    {
        for (int attempt = 0; attempt < Attempts; attempt++)
        {
            if (TryGuess(random, possible) is { } hands)
            {
                return hands;
            }
        }

        return TryGuess(random, [CardSet.Full, CardSet.Full, CardSet.Full, CardSet.Full])!;
    }

    private CardSet[]? TryGuess(Random random, CardSet[] allowed)
    {
        CardSet[] hands = new CardSet[Seat.Count];
        Span<int> left = [room[0], room[1], room[2], room[3]];

        for (CardSet rest = unseen; !rest.IsEmpty;)
        {
            Card card = rest.At(random.Next(rest.Count));
            rest = rest.Without(card);
            int options = 0;

            for (int seat = 0; seat < Seat.Count; seat++)
            {
                options += allowed[seat].Contains(card) ? left[seat] : 0;
            }

            if (options == 0)
            {
                return null;
            }

            int pick = random.Next(options);
            int taker = 0;

            for (; taker < Seat.Count; taker++)
            {
                pick -= allowed[taker].Contains(card) ? left[taker] : 0;

                if (pick < 0)
                {
                    break;
                }
            }

            hands[taker] = hands[taker].With(card);
            left[taker]--;
        }

        return hands;
    }
}
