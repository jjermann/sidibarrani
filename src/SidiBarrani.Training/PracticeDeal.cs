using System.Collections.Generic;
using System.Threading;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;

namespace SidiBarrani.Training;

/// <summary>
/// The four hands of a practice round, and how their tricks end. That depends only on the game type and on who leads, not on how high was
/// bid, so it is worked out at most once for each, however many biddings are tried on the deal.
/// </summary>
public sealed class PracticeDeal(IReadOnlyList<CardSet> hands)
{
    private const int ExactTricks = 5;

    private static readonly ThreadLocal<Foresight> Foresight = new(() => new Foresight(ExactTricks));

    private readonly Outcome?[] ends = new Outcome?[GameTypes.Count * Seat.Count];

    public IReadOnlyList<CardSet> Hands { get; } = hands;

    public Outcome EndOf(CardPlay play)
    {
        int which = ((int)play.Type * Seat.Count) + play.Leader.Number;

        lock (ends)
        {
            if (ends[which] is not { } end)
            {
                Foresight.Value!.Forget();
                end = Foresight.Value.EndOf(play);
                ends[which] = end;
            }

            return end;
        }
    }
}
