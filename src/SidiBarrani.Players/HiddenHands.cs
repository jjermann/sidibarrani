using System;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;

namespace SidiBarrani.Players;

/// <summary>
/// Guesses who holds the cards a seat does not see. Every guess fits what was played, and one that is twice as likely comes up twice
/// as often: how likely, says a weight for every card and seat.
/// </summary>
public sealed class HiddenHands
{
    private const int CardsPerHand = 9;
    private const int Places = CardsPerHand + 1;
    private const int Others = Seat.Count - 1;

    private readonly Card[] cards;
    private readonly Seat[] others;
    private readonly int[] sizes;
    private readonly double[] weights;

    // For the cards from a certain one on: the sum over all ways to deal them when the first two of the others still get so many.
    private readonly double[] ways;

    /// <param name="own">The seat that guesses.</param>
    /// <param name="hand">What it holds.</param>
    /// <param name="tricks">What everybody has seen of the tricks, if there are any yet.</param>
    /// <param name="weightOf">How likely a seat holds a card, compared with the other seats.</param>
    public HiddenHands(Seat own, CardSet hand, RememberedPlay tricks, Func<Card, Seat, double> weightOf)
    {
        cards = [.. CardSet.Full.Except(hand).Except(tricks.Gone).ToList()];
        others = [own.Next, own.Partner, own.Previous];
        sizes = [.. others.Select(seat => CardsPerHand - Enumerable.Range(0, tricks.Count).Count(i => tricks[i].Seat == seat.Number))];
        weights = [.. cards.SelectMany(card => others.Select(seat => tricks.MissingAt(seat).Contains(card) ? 0 : weightOf(card, seat)))];
        ways = new double[(cards.Length + 1) * Places * Places];
        ways[WaysAt(cards.Length, 0, 0)] = 1;

        for (int card = cards.Length - 1; card >= 0; card--)
        {
            CountWays(card);
        }
    }

    /// <summary>One guess: the hands of all seats, that of the own seat empty.</summary>
    public CardSet[] Guess(Random random)
    {
        CardSet[] hands = new CardSet[Seat.Count];
        int first = sizes[0];
        int second = sizes[1];

        for (int card = 0; card < cards.Length; card++)
        {
            double toFirst = first > 0 ? weights[card * Others] * ways[WaysAt(card + 1, first - 1, second)] : 0;
            double toSecond = second > 0 ? weights[(card * Others) + 1] * ways[WaysAt(card + 1, first, second - 1)] : 0;
            double pick = random.NextDouble() * ways[WaysAt(card, first, second)];
            int taker = pick < toFirst ? 0 : pick < toFirst + toSecond ? 1 : 2;
            first -= taker == 0 ? 1 : 0;
            second -= taker == 1 ? 1 : 0;
            hands[others[taker].Number] = hands[others[taker].Number].With(cards[card]);
        }

        return hands;
    }

    private static int WaysAt(int card, int first, int second) => (((card * Places) + first) * Places) + second;

    private void CountWays(int card)
    {
        int left = cards.Length - card;

        for (int first = 0; first <= Math.Min(left, sizes[0]); first++)
        {
            for (int second = 0; second <= Math.Min(left - first, sizes[1]); second++)
            {
                if (left - first - second <= sizes[2])
                {
                    ways[WaysAt(card, first, second)] =
                        (first > 0 ? weights[card * Others] * ways[WaysAt(card + 1, first - 1, second)] : 0)
                        + (second > 0 ? weights[(card * Others) + 1] * ways[WaysAt(card + 1, first, second - 1)] : 0)
                        + (left > first + second ? weights[(card * Others) + 2] * ways[WaysAt(card + 1, first, second)] : 0);
                }
            }
        }
    }
}
