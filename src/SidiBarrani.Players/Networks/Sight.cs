using System;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Players.Networks;

/// <summary>
/// What a seat sees of a round, as marks: numbers of what is so. There is a list for each suit, where the same number always means the
/// same, and one for the table as a whole. So a network learns about one suit what then holds for all, and a suit can never become a
/// secret signal. The sight only reads what this seat knows; it can be used again and again.
/// </summary>
public sealed class Sight
{
    public const int Lists = SuitCount + 1;

    /// <summary>How many different marks a suit can have in the bidding, and the table.</summary>
    public const int OfSuit = IsHighest + 1;
    public const int OfTable = Strangers + Seat.Count - 1;

    /// <summary>The same for the tricks: their marks come after those of the bidding, which stay in sight.</summary>
    public const int OfSuitInTricks = Role + 4;
    public const int OfTableInTricks = Winners + Seat.Count;

    /// <summary>More marks than any list ever has.</summary>
    public const int MostMarks = 72;

    /// <summary>Where the marks begin that tell which of the others are strangers: the next one, the partner, the previous one.</summary>
    public const int Strangers = Rules + 26;

    private const int SuitCount = 4;
    private const int Heights = 32;
    private const int FarTens = 26;
    private const int NearTens = 41;

    // Practice games go to 2000 points: whoever is farther away than that looks as if they were just there.
    private const int FarthestPractised = 20;

    // A table that begins even higher looks as if it began here.
    private const int HighestPractised = 60;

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

    // A suit in the tricks. Every card is somewhere: in the own hand, with how many cards still out beat it; still out, with the seats that
    // may hold it; or played, with who did that how.
    private const int Beaten = OfSuit;
    private const int StillOut = Beaten + (Strengths * Card.RanksPerSuit);
    private const int Played = StillOut + (HoldersInQuestion * Card.RanksPerSuit);
    private const int When = Played + (Manners * Seat.Count * Card.RanksPerSuit);
    private const int OnTable = When + (TricksPerRound * Card.RanksPerSuit);
    private const int Wins = OnTable + ((Seat.Count - 1) * Card.RanksPerSuit);
    private const int IsAhead = Wins + Card.RanksPerSuit;
    private const int IsLed = IsAhead + Card.RanksPerSuit;
    private const int HowManyOut = IsLed + 1;
    private const int Role = HowManyOut + Card.RanksPerSuit + 1;

    // The table in the tricks.
    private const int InTrick = OfTable;
    private const int Ahead = InTrick + Seat.Count;
    private const int PointsInTrick = Ahead + Seat.Count;
    private const int ToMakeIt = PointsInTrick + MostInTrick;
    private const int ToBringItDown = ToMakeIt + PointMarks;
    private const int Trick = ToBringItDown + PointMarks;
    private const int Winners = Trick + TricksPerRound;

    private const int Strengths = 4;
    private const int HoldersInQuestion = 7;
    private const int Manners = 4;
    private const int TricksPerRound = 9;
    private const int MostInTrick = 64;

    // Exactly, and roughly in tens.
    private const int MostPoints = CardValues.AllPoints + 1;
    private const int PointMarks = MostPoints + 1 + (MostPoints / 10) + 1;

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

    /// <summary>Looks at the round from the seat that is asked.</summary>
    public void Look(Playout round)
    {
        if (round.IsBidding)
        {
            LookAtBidding(round, round.Asked);
        }
        else
        {
            LookAtTricks(round, round.Tricks);
        }
    }

    private void LookAtBidding(Playout round, Seat own)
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
        LookAtStrangers(round, own);
    }

    /// <summary>What stays in sight of the bidding during the tricks. It is the same for all of them, so it is worth keeping.</summary>
    public void LookAtContract(Playout round, Seat own)
    {
        Array.Clear(counts);
        LookAtCalls(round, own);
        LookAtHighestBid(round.Bidding, own);
        LookAtScore(round, own);
        LookAtRules(round.Rules);
        LookAtStrangers(round, own);
    }

    private void LookAtTricks(Playout round, in RememberedPlay tricks)
    {
        ref readonly CardPlay play = ref tricks.Play;
        Seat own = play.Turn;
        Take(round.ContractFor(own));
        CardSet hand = play.HandOf(own);
        CardSet others = CardSet.Full.Except(hand).Except(tricks.Gone);
        LookAtOwnCards(play, hand, others);
        LookAtCardsOut(tricks, own, others);

        for (int i = 0; i < tricks.Count; i++)
        {
            LookAtPlayed(tricks[i], own, i - (tricks.Count - play.CardsInTrick));
        }

        for (Suit suit = Suit.Hearts; suit <= Suit.Clubs; suit++)
        {
            Mark(suit, Role + RoleOf(suit, play.Type));
            Mark(suit, HowManyOut + others.OfSuit(suit).Count);
        }

        if (play.CardsInTrick > 0)
        {
            Mark(play.Led, IsLed);
            Mark(play.Best.Suit, IsAhead + (int)play.Best.Rank);
            MarkTable(Ahead + play.BestBy.StepsAfter(own));
            MarkTable(PointsInTrick + Math.Min(play.PointsInTrick, MostInTrick - 1));
        }

        MarkTable(InTrick + play.CardsInTrick);
        LookAtPoints(round.Bidding, play, own);
    }

    // Loads what was packed before.
    private void Take(short[] packed)
    {
        int at = Lists;

        for (int list = 0; list < Lists; list++)
        {
            counts[list] = packed[list];
            packed.AsSpan(at, counts[list]).CopyTo(marks.AsSpan(list * MostMarks));
            at += counts[list];
        }
    }

    private void LookAtOwnCards(in CardPlay play, CardSet hand, CardSet others)
    {
        for (CardSet rest = hand; !rest.IsEmpty; rest = rest.Rest())
        {
            Card card = rest.First;
            int stronger = others.Common(CardValues.Stronger(play.Type, card)).Count;
            Mark(card.Suit, Beaten + (Math.Min(stronger, Strengths - 1) * Card.RanksPerSuit) + (int)card.Rank);

            if (play.CardsInTrick > 0 && play.Beats(card))
            {
                Mark(card.Suit, Wins + (int)card.Rank);
            }
        }
    }

    private void LookAtCardsOut(in RememberedPlay tricks, Seat own, CardSet others)
    {
        CardSet next = tricks.MissingAt(own.Next);
        CardSet partner = tricks.MissingAt(own.Partner);
        CardSet previous = tricks.MissingAt(own.Previous);

        for (CardSet rest = others; !rest.IsEmpty; rest = rest.Rest())
        {
            Card card = rest.First;
            int without = (next.Contains(card) ? 1 : 0) + (partner.Contains(card) ? 2 : 0) + (previous.Contains(card) ? 4 : 0);
            Mark(card.Suit, StillOut + (Math.Min(without, HoldersInQuestion - 1) * Card.RanksPerSuit) + (int)card.Rank);
        }
    }

    // Of the cards on the table counts in which order they lie there, of all others in which trick they went.
    private void LookAtPlayed(PlayedCard played, Seat own, int place)
    {
        Card card = played.Card;
        int who = new Seat(played.Seat).StepsAfter(own);
        Mark(card.Suit, Played + ((((int)played.Manner * Seat.Count) + who) * Card.RanksPerSuit) + (int)card.Rank);
        Mark(card.Suit, (place < 0 ? When + (played.Trick * Card.RanksPerSuit) : OnTable + (place * Card.RanksPerSuit)) + (int)card.Rank);
    }

    // What the bidding team still needs for its bid, and the others against it.
    private void LookAtPoints(Bidding bidding, in CardPlay play, Seat own)
    {
        Team bidders = bidding.HighestBy.Team;
        int bid = bidding.Highest!.Value.Points;
        MarkPoints(ToMakeIt, bid - play.Points.Of(bidders));
        MarkPoints(ToBringItDown, MostPoints - Math.Min(bid, CardValues.AllPoints) - play.Points.Of(bidders.Other));
        MarkTable(Trick + play.Tricks);

        for (int seat = 0; seat < Seat.Count; seat++)
        {
            MarkTableIf((play.Winners & (1 << seat)) != 0, Winners + new Seat(seat).StepsAfter(own));
        }
    }

    private void MarkPoints(int first, int points)
    {
        int needed = Math.Clamp(points, 0, MostPoints);
        MarkTable(first + needed);
        MarkTable(first + MostPoints + 1 + (needed / 10));
    }

    private static int RoleOf(Suit suit, GameType type) =>
        type.HasTrump ? (suit == (Suit)type ? 0 : 1) : type == GameType.Obenabe ? 2 : 3;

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
        MarkTableIf(rules.LowestBid > house.LowestBid && rules.LowestBid < HighestPractised, Rules + 24);
        MarkTableIf(rules.LowestBid >= HighestPractised, Rules + 25);
    }

    private void LookAtStrangers(Playout round, Seat own)
    {
        MarkTableIf(round.AreStrangers(own, own.Next), Strangers);
        MarkTableIf(round.AreStrangers(own, own.Partner), Strangers + 1);
        MarkTableIf(round.AreStrangers(own, own.Previous), Strangers + 2);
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
