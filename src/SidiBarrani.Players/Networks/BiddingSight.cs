using System;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Players.Networks;

/// <summary>
/// What a network sees in the bidding, as numbers around 0 to 1, always from its own seat. It comes from the view alone, and
/// training uses the same: a network that is trained on something else than it sees in a game would be worthless.
/// </summary>
public static class BiddingSight
{
    public const int Size = Card.Count + (Seat.Count * (GameTypes.Count + 1)) + 13 + 1 + 3 + Seat.Count + 15;

    private const float Hundred = 100;

    public static float[] Of(GameView view)
    {
        float[] sight = new float[Size];
        Write(view, sight);

        return sight;
    }

    public static void Write(GameView view, Span<float> sight)
    {
        sight.Clear();
        Pen pen = new(sight);

        foreach (Card card in view.Hand)
        {
            pen.Mark(card.Number);
        }

        pen.Skip(Card.Count);
        WriteCalls(view, ref pen);
        WriteHighest(view, ref pen);
        pen.Write(view.Doubled == Doubling.Sidi);
        pen.WriteOneOf(3, (int)view.Question - (int)Question.Speak);
        pen.WriteOneOf(Seat.Count, view.FirstLeader?.StepsAfter(view.Seat) ?? -1);
        WriteRules(view.Rules, ref pen);
    }

    // For every seat what it has bid in every game type, and whether passing was the last it said.
    private static void WriteCalls(GameView view, ref Pen pen)
    {
        const int PerSeat = GameTypes.Count + 1;

        foreach (Step call in view.Calls)
        {
            int seat = call.Seat.StepsAfter(view.Seat) * PerSeat;

            if (call.Answer.Bid is { } bid)
            {
                pen.Mark(seat + (int)bid.Type, Height(bid));
                pen.Mark(seat + GameTypes.Count, 0);
            }
            else if (call.Answer.Kind == AnswerKind.Pass)
            {
                pen.Mark(seat + GameTypes.Count);
            }
        }

        pen.Skip(Seat.Count * PerSeat);
    }

    private static void WriteHighest(GameView view, ref Pen pen)
    {
        pen.Write(view.HighestBid is { } bid ? Height(bid) : 0);
        pen.Write(view.HighestBid?.Points == RuleSet.MatchPoints);
        pen.Write(view.HighestBid?.Points == RuleSet.GeneralPoints);
        pen.WriteOneOf(GameTypes.Count, view.HighestBid is { } highest ? (int)highest.Type : -1);
        pen.WriteOneOf(Seat.Count, view.HighestBidBy?.StepsAfter(view.Seat) ?? -1);
    }

    private static void WriteRules(RuleSet rules, ref Pen pen)
    {
        pen.Write(rules.Doubling != Doubling.None);
        pen.Write(rules.Doubling == Doubling.SidiAndBarrani);
        pen.WriteOneOf(3, (int)rules.SidiChance);
        pen.Write(rules.FirstCard == FirstCard.HighestBidder);
        pen.Write(rules.Multiplies == Multiplies.BidOnly);
        pen.Write(rules.BiddersKeepPointsWhenFailed);
        pen.Write(rules.OthersKeepPointsAfterBarrani);
        pen.Write(rules.MatchBonus);
        pen.Write(rules.General == General.WhenBid);
        pen.Write(rules.General == General.Always);
        pen.Write(rules.AfterPassing == AfterPassing.OutForThisRound);
        pen.Write(rules.ElevenInUndenufe == ElevenInUndenufe.Ace);
        pen.Write(rules.Counting == Counting.Points);
    }

    // A Match or a General is told apart by marks of its own.
    private static float Height(Bid bid) => Math.Min(bid.Points, 2 * Hundred) / Hundred;

    /// <summary>Writes numbers one after the other.</summary>
    private ref struct Pen(Span<float> paper)
    {
        private readonly Span<float> paper = paper;
        private int at;

        public readonly void Mark(int offset, float value = 1) => paper[at + offset] = value;

        public void Skip(int count) => at += count;

        public void Write(float value) => paper[at++] = value;

        public void Write(bool isTrue) => Write(isTrue ? 1f : 0f);

        public void WriteOneOf(int count, int chosen)
        {
            if (chosen >= 0)
            {
                Mark(chosen);
            }

            at += count;
        }
    }
}
