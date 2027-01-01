using System;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Players.Networks;

/// <summary>
/// What a seat sees of the bidding, as marks: numbers of what is so. There is a list for each suit, where the same number always means
/// the same, and one for the table as a whole. So a network learns about one suit what then holds for all, and a suit can never become a
/// secret signal. The sight only reads what this seat knows; it can be used again and again.
/// </summary>
public sealed class Sight
{
    public const int Lists = SuitCount + 1;

    /// <summary>How many different marks a suit can have, and the table.</summary>
    public const int OfSuit = IsHighest + 1;
    public const int OfTable = Rules + 24;

    private const int SuitCount = 4;
    private const int MostMarks = 64;
    private const int Heights = 32;
    private const int FarTens = 26;
    private const int NearTens = 41;

    // Practice games go to 2000 points: whoever is farther away than that looks as if they were just there.
    private const int FarthestPractised = 20;

    // A suit: where the numbers of each kind of mark begin.
    private const int Held = 0;
    private const int Bids = Held + Card.RanksPerSuit;
    private const int IsHighest = Bids + (Seat.Count * Heights);

    // The table.
    private const int Asked = 0;
    private const int Height = Asked + 5;
    private const int HighestNoTrump = Height + Heights;
    private const int Doubled = HighestNoTrump + 2;
    private const int Bidder = Doubled + 2;
    private const int Doubler = Bidder + Seat.Count;
    private const int FirstLeader = Doubler + Seat.Count;
    private const int Passed = FirstLeader + Seat.Count;
    private const int NoTrumpBids = Passed + Seat.Count;
    private const int Far = NoTrumpBids + (2 * Seat.Count * Heights);
    private const int Near = Far + (2 * FarTens);
    private const int Rules = Near + (2 * NearTens);

    private readonly short[] marks = new short[Lists * MostMarks];
    private readonly int[] counts = new int[Lists];

    public ReadOnlySpan<short> this[int list] => marks.AsSpan(list * MostMarks, counts[list]);

    /// <summary>A copy to keep: how long each list is, then the lists one after the other.</summary>
    public short[] Packed()
    {
        short[] packed = new short[Lists + counts.Sum()];
        int at = Lists;

        for (int list = 0; list < Lists; list++)
        {
            packed[list] = (short)counts[list];
            this[list].CopyTo(packed.AsSpan(at));
            at += counts[list];
        }

        return packed;
    }

    /// <summary>Looks at the bidding from a seat, while it goes on or when it is over.</summary>
    public void Look(Playout round, Seat own)
    {
        Array.Clear(counts);
        MarkTable(Asked + (int)round.Bidding.Question);

        for (CardSet rest = round.DealtTo(own); !rest.IsEmpty; rest = rest.Rest())
        {
            Mark(rest.First.Suit, Held + (int)rest.First.Rank);
        }

        LookAtCalls(round, own);
        LookAtHighestBid(round.Bidding, own);
        LookAtScore(round, own);
        LookAtRules(round.Rules);
    }

    // Every bid of every seat. Bids only rise, so this also tells in which order they were made.
    private void LookAtCalls(Playout round, Seat own)
    {
        Span<bool> hasPassed = stackalloc bool[Seat.Count];

        foreach (Step call in round.Calls)
        {
            int who = call.Seat.StepsAfter(own);
            hasPassed[who] = call.Answer.Kind == AnswerKind.Pass;

            if (call.Answer.Bid is { Type: GameType type })
            {
                int bid = (who * Heights) + call.Answer.Height;

                if (type.HasTrump)
                {
                    Mark((Suit)type, Bids + bid);
                }
                else
                {
                    MarkTable(NoTrumpBids + ((type - GameType.Obenabe) * Seat.Count * Heights) + bid);
                }
            }
            else if (call.Answer.Kind != AnswerKind.Pass)
            {
                MarkTable(Doubler + who);
            }
        }

        for (int who = 0; who < Seat.Count; who++)
        {
            MarkTableIf(hasPassed[who], Passed + who);
        }

        if (round.Bidding.FirstLeader is { } leader)
        {
            MarkTable(FirstLeader + leader.StepsAfter(own));
        }
    }

    private void LookAtHighestBid(Bidding bidding, Seat own)
    {
        if (bidding.Highest is not { } highest)
        {
            return;
        }

        MarkTable(Height + Answer.Say(highest).Height);
        MarkTable(Bidder + bidding.HighestBy.StepsAfter(own));
        MarkTableIf(bidding.Doubled != Doubling.None, Doubled + (int)bidding.Doubled - 1);

        if (highest.Type.HasTrump)
        {
            Mark((Suit)highest.Type, IsHighest);
        }
        else
        {
            MarkTable(HighestNoTrump + (highest.Type - GameType.Obenabe));
        }
    }

    // How far both teams are from the end of the game: roughly, and exactly when it is near.
    private void LookAtScore(Playout round, Seat own)
    {
        for (int which = 0; which < 2; which++)
        {
            int tens = WinChance.Missing(round.Rules, round.Score, which == 0 ? own.Team : own.Team.Other);
            MarkTable(Far + (which * FarTens) + Math.Min(tens / 10, FarthestPractised));
            MarkTable(Near + (which * NearTens) + Math.Min(tens, NearTens - 1));
        }
    }

    // Only what differs from the house rules.
    private void LookAtRules(RuleSet rules)
    {
        RuleSet house = RuleSet.House;
        MarkTableIf(rules.Doubling != house.Doubling, Rules + (int)rules.Doubling);
        MarkTableIf(rules.SidiChance != house.SidiChance, Rules + 3 + (int)rules.SidiChance);
        MarkTableIf(rules.Undertrumping != house.Undertrumping, Rules + 6 + (int)rules.Undertrumping);
        MarkTableIf(rules.General != house.General, Rules + 9 + (int)rules.General);
        MarkTableIf(rules.FirstCard != house.FirstCard, Rules + 12);
        MarkTableIf(rules.Multiplies != house.Multiplies, Rules + 13);
        MarkTableIf(rules.BiddersKeepPointsWhenFailed != house.BiddersKeepPointsWhenFailed, Rules + 14);
        MarkTableIf(rules.OthersKeepPointsAfterBarrani != house.OthersKeepPointsAfterBarrani, Rules + 15);
        MarkTableIf(rules.MatchBonus != house.MatchBonus, Rules + 16);
        MarkTableIf(rules.AfterPassing != house.AfterPassing, Rules + 17);
        MarkTableIf(rules.ElevenInUndenufe != house.ElevenInUndenufe, Rules + 18);
        MarkTableIf(rules.Counting != house.Counting, Rules + 19);
        MarkTableIf(rules.BothReachTarget != house.BothReachTarget, Rules + 20);
        MarkTableIf(rules.NoTrumpGames != house.NoTrumpGames, Rules + 21);
        MarkTableIf(rules.Bid157 != house.Bid157, Rules + 22);
        MarkTableIf(rules.BidStep != house.BidStep, Rules + 23);
    }

    private void Mark(Suit suit, int mark) => marks[((int)suit * MostMarks) + counts[(int)suit]++] = (short)mark;

    private void MarkTable(int mark) => marks[(SuitCount * MostMarks) + counts[SuitCount]++] = (short)mark;

    private void MarkTableIf(bool isSo, int mark)
    {
        if (isSo)
        {
            MarkTable(mark);
        }
    }
}
