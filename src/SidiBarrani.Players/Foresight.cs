using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Players;

/// <summary>
/// Tells how open hands will end: plays the first tricks by common sense and works out the last ones exactly. That is quick and true to
/// what good players make of the same hands at the table, see docs/training.md.
/// </summary>
public sealed class Foresight
{
    private const int TricksPerRound = 9;
    private const int TableBits = 14;

    // So many tricks before the end it stops playing and works out the rest, half a millisecond each time.
    private const int ExactTricks = 5;

    // Whether a seat takes the rest alone, for the cards that are left at the beginning of a trick.
    private readonly Dictionary<(ulong Left, int Seat), bool> alone = [];

    private PerfectPlay Perfect { get; } = new(TableBits);

    /// <summary>Necessary for every new deal: about one deal it remembers what it has worked out.</summary>
    public void Forget()
    {
        Perfect.Forget();
        alone.Clear();
    }

    public Outcome EndOf(CardPlay play)
    {
        CardPlay current = play;

        while (TricksPerRound - current.Tricks > ExactTricks)
        {
            current.Play(CommonSense.Pick(current));
        }

        int first = Perfect.PointsOfFirst(current);
        int own = Math.Clamp(first, 0, CardValues.AllPoints);
        int winners = own == first ? 0b1111 : first < 0 ? 0b1010 : 0b0101;

        return new Outcome(new TeamPoints(own, CardValues.AllPoints - own), IsGeneral(current, winners) ? current.Winners : winners);
    }

    // A Match is a General if one seat has taken everything so far and can take the rest as well.
    private bool IsGeneral(CardPlay play, int winners) =>
        winners != 0b1111
        && play.Tricks > 0
        && BitOperations.PopCount((uint)play.Winners) == 1
        && TakesTheRest(play, BitOperations.Log2((uint)play.Winners));

    // The partner helps, and the others do what they can. It ends with the first trick that goes to somebody else, so it does not take
    // long.
    private bool TakesTheRest(CardPlay play, int seat)
    {
        if (play.IsOver)
        {
            return true;
        }

        if (play.CardsInTrick > 0)
        {
            return TriesToTakeTheRest(play, seat);
        }

        (ulong, int) position = (Seat.All.Aggregate(CardSet.Empty, (left, other) => left.Union(play.HandOf(other))).Bits, seat);

        if (!alone.TryGetValue(position, out bool takes))
        {
            takes = TriesToTakeTheRest(play, seat);
            alone[position] = takes;
        }

        return takes;
    }

    private bool TriesToTakeTheRest(CardPlay play, int seat)
    {
        bool helps = play.Turn.Number % 2 == seat % 2;
        bool takes = !helps;

        for (CardSet rest = play.Allowed(); !rest.IsEmpty && takes != helps; rest = rest.Rest())
        {
            CardPlay next = play;
            next.Play(rest.First);
            takes = (next.CardsInTrick > 0 || next.Leader.Number == seat) && TakesTheRest(next, seat);
        }

        return takes;
    }
}
