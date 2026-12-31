using System;
using System.Linq;
using System.Numerics;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Players;

/// <summary>
/// The best play when all four hands lie open. A player who has guessed the hidden hands works out with it how such a guess ends; it never
/// gets to see the real ones. What a team writes down never falls with its card points, so the play that brings the most points is the
/// best one for every bid. Every thought at the table asks it hundreds of times: this one file prefers speed over style.
/// </summary>
/// <remarks>
/// It only answers whether the first team can still get so many points, and halves what is possible until that is known well enough. The
/// cards of a suit are numbered by strength, so a stronger card is simply a higher number.
/// </remarks>
public sealed class PerfectPlay
{
    /// <summary>What a Match counts more than all points: the round is worth 257 to the first team, or -100 if the others make it.</summary>
    public const int MatchBonus = RuleSet.MatchPoints - CardValues.AllPoints;

    private const int Suits = 4;
    private const int Ranks = Card.RanksPerSuit;
    private const int NoTrump = -1;
    private const int NoCard = -1;
    private const int FirstTakes = 1;
    private const int SecondTakes = 2;
    private const int DealBits = 41;
    private const ulong SuitMask = (1UL << Ranks) - 1;

    private static readonly byte[] SuitOf = [.. Enumerable.Range(0, Card.Count).Select(card => (byte)(card / Ranks))];
    private static readonly byte[][] Numbers = [.. GameTypes.All.Select(NumbersOf)];
    private static readonly byte[][] PointsWithSix = [.. GameTypes.All.Select(type => PointsOf(type, ElevenInUndenufe.Six))];
    private static readonly byte[][] PointsWithAce = [.. GameTypes.All.Select(type => PointsOf(type, ElevenInUndenufe.Ace))];

    private readonly Known[] known;
    private readonly int shift;
    private readonly ulong[] hands = new ulong[Seat.Count];
    private byte[] points = [];
    private int trump;
    private Undertrumping undertrumping;
    private ulong deal;

    /// <param name="tableBits">How much it can remember: 14 is enough for five cards each, 20 for all nine.</param>
    public PerfectPlay(int tableBits)
    {
        known = new Known[1 << tableBits];
        shift = 64 - tableBits;
    }

    /// <summary>How many positions it has looked at, for measuring.</summary>
    public long Looked { get; private set; }

    /// <summary>
    /// How the nine tricks end if from here on everybody plays perfectly. Whether the bid is made is exact, the points may be off by half
    /// the tolerance.
    /// </summary>
    public Outcome EndOf(CardPlay play, Bid bid, Team bidders, int tolerance)
    {
        int first = PointsOfFirst(play, FirstNeeds(bid, bidders), tolerance);
        int winners = first > CardValues.AllPoints ? 0b0101 : first < 0 ? 0b1010 : 0b1111;

        // Whoever has taken all tricks alone so far is expected to go on like that.
        bool isAlone = play.Tricks > 0 && BitOperations.PopCount((uint)play.Winners) == 1;
        int own = Math.Clamp(first, 0, CardValues.AllPoints);

        return new Outcome(new TeamPoints(own, CardValues.AllPoints - own), winners != 0b1111 && isAlone ? play.Winners : winners);
    }

    /// <summary>Card points of the first team at the end, with a Match, if from here on everybody plays perfectly.</summary>
    public int PointsOfFirst(CardPlay play) => PointsOfFirst(play, CardValues.AllPoints / 2, tolerance: 0);

    /// <summary>Necessary for every new deal, because what was worked out is remembered only by which cards are left.</summary>
    public void Forget() => deal++;

    // The points of the first team that decide about the bid.
    private static int FirstNeeds(Bid bid, Team bidders) =>
        bidders == Team.First ? Math.Min(bid.Points, RuleSet.MatchPoints)
        : bid.Points > CardValues.AllPoints ? 0
        : CardValues.AllPoints + 1 - bid.Points;

    // For every card its place in the order of its suit.
    private static byte[] NumbersOf(GameType type) =>
        [.. Enumerable.Range(0, Card.Count).Select(number => new Card(number)).Select(card => (byte)(((int)card.Suit * Ranks) + Ranks - 1 - CardValues.Stronger(type, card).Count))];

    // The same the other way round: what the card with this place counts.
    private static byte[] PointsOf(GameType type, ElevenInUndenufe eleven)
    {
        byte[] points = new byte[Card.Count];

        for (int number = 0; number < Card.Count; number++)
        {
            points[NumbersOf(type)[number]] = (byte)CardValues.Points(type, new Card(number), eleven);
        }

        return points;
    }

    private int PointsOfFirst(CardPlay play, int question, int tolerance)
    {
        TakeUp(play);
        int left = CardValues.AllPoints - play.Points.First - play.Points.Second;
        int takers = ((play.Winners & 0b0101) != 0 ? FirstTakes : 0) | ((play.Winners & 0b1010) != 0 ? SecondTakes : 0);
        int low = play.Points.First - ((takers & FirstTakes) != 0 ? 0 : MatchBonus);
        int high = play.Points.First + left + ((takers & SecondTakes) != 0 ? 0 : MatchBonus);

        for (int target = Math.Clamp(question, low + 1, Math.Max(low + 1, high)); high - low > tolerance; target = (low + high + 1) / 2)
        {
            int needed = target - play.Points.First;
            bool isReached = play.CardsInTrick == 0
                ? Reaches(play.Leader.Number, needed, left, takers)
                : Try(play.Turn.Number, play.CardsInTrick, (int)play.Led, Numbers[(int)play.Type][play.Best.Number], play.BestBy.Number, play.PointsInTrick, needed, left, takers, NoCard, out _);

            if (isReached)
            {
                low = target;
            }
            else
            {
                high = target - 1;
            }

            // Nobody makes 158 to 256 points: there is a Match or there is none.
            low = low > CardValues.AllPoints ? RuleSet.MatchPoints : low is > -MatchBonus and < 0 ? 0 : low;
            high = high is > CardValues.AllPoints and < RuleSet.MatchPoints ? CardValues.AllPoints : high is > -MatchBonus and < 0 ? -MatchBonus : high;
        }

        return (low + high) / 2;
    }

    private void TakeUp(CardPlay play)
    {
        byte[] numbers = Numbers[(int)play.Type];

        for (int seat = 0; seat < Seat.Count; seat++)
        {
            ulong hand = 0;

            for (CardSet rest = play.HandOf(new Seat(seat)); !rest.IsEmpty; rest = rest.Rest())
            {
                hand |= 1UL << numbers[rest.First.Number];
            }

            hands[seat] = hand;
        }

        points = (play.Rules.ElevenInUndenufe == ElevenInUndenufe.Six ? PointsWithSix : PointsWithAce)[(int)play.Type];
        trump = play.Type.HasTrump ? (int)play.Type : NoTrump;
        undertrumping = play.Rules.Undertrumping;
    }

    // Can the first team, at the beginning of a trick, still get so many points? "left" is what is still to be had, with the last trick.
    private bool Reaches(int leader, int needed, int left, int takers)
    {
        ulong first = hands[0] | hands[2];
        ulong second = hands[1] | hands[3];

        if (first == 0)
        {
            return needed <= (takers == FirstTakes ? MatchBonus : takers == SecondTakes ? -MatchBonus : 0);
        }

        (int least, int most) = Limits(leader, first, second, left, takers);

        if (needed <= least || needed > most)
        {
            return needed <= least;
        }

        ulong key = first | second | ((ulong)leader << 36) | ((ulong)takers << 38) | (1UL << 40) | (deal << DealBits);
        ref Known entry = ref known[(key * 0x9E3779B97F4A7C15UL) >> shift];
        int hint = NoCard;

        if (entry.Key == key)
        {
            if (needed <= entry.Low || needed > entry.High)
            {
                return needed <= entry.Low;
            }

            hint = entry.Best;
        }

        Looked++;
        bool isReached = Try(leader, 0, 0, 0, leader, 0, needed, left, takers, hint, out int best);

        // The place may have been taken in the meantime.
        if (entry.Key != key)
        {
            entry = new Known { Key = key, Low = short.MinValue, High = short.MaxValue };
        }

        entry.Best = (short)best;
        entry.Low = isReached ? (short)Math.Max(entry.Low, needed) : entry.Low;
        entry.High = isReached ? entry.High : (short)Math.Min(entry.High, needed - 1);

        return isReached;
    }

    // The least and the most the first team can still get, as far as that can be seen at a glance.
    private (int Least, int Most) Limits(int leader, ulong first, ulong second, int left, int takers)
    {
        int sureOfFirst = 0;
        int sureOfSecond = 0;
        bool isTrumpOut = false;

        if (trump != NoTrump)
        {
            // A trump that is higher than all of the other team always takes its trick, or the partner does.
            ulong mask = SuitMask << (trump * Ranks);
            ulong trumpsOfFirst = first & mask;
            ulong trumpsOfSecond = second & mask;
            sureOfFirst = PointsAbove(trumpsOfFirst, trumpsOfSecond);
            sureOfSecond = PointsAbove(trumpsOfSecond, trumpsOfFirst);
            isTrumpOut = ((first | second) & ~hands[leader] & mask) != 0;
        }

        // Without trumps against them the highest cards of whoever leads can be cashed one after the other.
        if (!isTrumpOut)
        {
            ulong own = hands[leader];
            ulong others = (first | second) & ~own;
            int sure = 0;

            for (int suit = 0; suit < Suits; suit++)
            {
                ulong mask = SuitMask << (suit * Ranks);
                sure += suit == trump ? 0 : PointsAbove(own & mask, others & mask);
            }

            sureOfFirst += (leader & 1) == 0 ? sure : 0;
            sureOfSecond += (leader & 1) == 1 ? sure : 0;
        }

        return (
            sureOfFirst > 0 || (takers & FirstTakes) != 0 ? sureOfFirst : -MatchBonus,
            sureOfSecond > 0 || (takers & SecondTakes) != 0 ? left - sureOfSecond : left + MatchBonus);
    }

    private int PointsAbove(ulong own, ulong others)
    {
        int sum = 0;

        for (ulong rest = own & ~((1UL << (64 - BitOperations.LeadingZeroCount(others))) - 1); rest != 0; rest &= rest - 1)
        {
            sum += points[BitOperations.TrailingZeroCount(rest)];
        }

        return sum;
    }

    // Tries the cards of the seat whose turn it is. The first team wants "yes", the second "no".
    private bool Try(int seat, int count, int led, int best, int bestSeat, int inTrick, int needed, int left, int takers, int hint, out int move)
    {
        bool isFirst = (seat & 1) == 0;
        ulong hand = hands[seat];
        Span<int> moves = stackalloc int[Ranks];
        int length = Moves(seat, count, led, best, bestSeat, hint, moves);
        move = moves[0] & 63;

        for (int i = 0; i < length; i++)
        {
            int card = moves[i] & 63;
            hands[seat] = hand & ~(1UL << card);
            bool wins = count == 0 || Beats(card, best);
            int winning = wins ? card : best;
            int winner = wins ? seat : bestSeat;
            int sum = inTrick + points[card];
            bool isReached;

            if (count == Seat.Count - 1)
            {
                // The last trick counts five more.
                sum = hands[seat] == 0 ? left : sum;
                isReached = (winner & 1) == 0
                    ? Reaches(winner, needed - sum, left - sum, takers | FirstTakes)
                    : Reaches(winner, needed, left - sum, takers | SecondTakes);
            }
            else
            {
                isReached = Try((seat + 1) & 3, count + 1, count == 0 ? SuitOf[card] : led, winning, winner, sum, needed, left, takers, NoCard, out _);
            }

            if (isReached == isFirst)
            {
                hands[seat] = hand;
                move = card;

                return isFirst;
            }
        }

        hands[seat] = hand;

        return !isFirst;
    }

    private bool Beats(int card, int best) => SuitOf[card] == SuitOf[best] ? card > best : SuitOf[card] == trump;

    // The same rules as CardPlay.Allowed, on cards numbered by strength.
    private ulong Allowed(ulong hand, int count, int led, int best)
    {
        if (count == 0)
        {
            return hand;
        }

        ulong follows = hand & (SuitMask << (led * Ranks));

        if (trump == NoTrump)
        {
            return follows == 0 ? hand : follows;
        }

        if (led == trump)
        {
            // The highest trump is the jack, the Puur: nobody has to give it away.
            return (follows & ~(1UL << ((trump * Ranks) + Ranks - 1))) == 0 ? hand : follows;
        }

        ulong trumps = hand & (SuitMask << (trump * Ranks));
        ulong forbidden = SuitOf[best] != trump
            || trumps == hand
            || undertrumping == Undertrumping.Always
            || (undertrumping == Undertrumping.WithoutLedSuit && follows == 0) ? 0 : trumps & ((1UL << best) - 1);

        return follows == 0 ? hand & ~forbidden : follows | (trumps & ~forbidden);
    }

    // The cards worth trying, the most promising first: of cards that count the same with nothing between them only the highest.
    private int Moves(int seat, int count, int led, int best, int bestSeat, int hint, Span<int> moves)
    {
        ulong hand = hands[seat];
        ulong others = (hands[0] | hands[1] | hands[2] | hands[3]) & ~hand;
        ulong between = others | (count == 0 ? 0 : 1UL << best);
        int length = 0;
        int above = NoCard;

        for (ulong rest = Allowed(hand, count, led, best); rest != 0;)
        {
            int card = 63 - BitOperations.LeadingZeroCount(rest);
            rest &= ~(1UL << card);
            bool isTwin = above != NoCard
                && points[above] == points[card]
                && SuitOf[above] == SuitOf[card]
                && (between & ((1UL << above) - (1UL << card))) == 0;
            above = card;

            if (isTwin)
            {
                continue;
            }

            int promise = card == hint ? 1000 : count == 0 ? PromiseOfLead(seat, card, others) : PromiseOfCard(seat, count, card, best, bestSeat);
            int move = ((promise + 512) << 6) | card;
            int at = length++;

            for (; at > 0 && moves[at - 1] < move; at--)
            {
                moves[at] = moves[at - 1];
            }

            moves[at] = move;
        }

        return length;
    }

    // First what surely wins, then a suit in which the partner does, then something cheap.
    private int PromiseOfLead(int seat, int card, ulong others)
    {
        ulong suit = SuitMask << (SuitOf[card] * Ranks);
        ulong higher = suit & ~((2UL << card) - 1);

        return (others & higher) == 0 ? 200 + points[card] + (SuitOf[card] == trump ? 50 : 0)
            : (hands[(seat + 2) & 3] & higher) > ((hands[(seat + 1) & 3] | hands[(seat + 3) & 3]) & suit) ? 100 + points[card]
            : -(2 * points[card]) - (card % Ranks);
    }

    private int PromiseOfCard(int seat, int count, int card, int best, int bestSeat)
    {
        bool isPartnerAhead = ((bestSeat ^ seat) & 1) == 0;
        bool isLast = count == Seat.Count - 1;
        int strength = (card % Ranks) + (SuitOf[card] == trump ? Ranks : 0);

        return Beats(card, best)
            ? isPartnerAhead ? (isLast ? 0 : 20) + points[card] - strength : 200 + (isLast ? points[card] : strength) - (SuitOf[card] == trump ? 30 : 0)
            : isPartnerAhead ? 100 + (4 * points[card]) - strength : -(4 * points[card]) - strength;
    }

    /// <summary>What is known about the beginning of a trick: the first team gets at least and at most so many points, and the best card.</summary>
    private struct Known
    {
        public ulong Key;
        public short Low;
        public short High;
        public short Best;
    }
}
