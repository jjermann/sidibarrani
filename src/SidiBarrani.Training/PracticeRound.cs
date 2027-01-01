using System.Collections.Generic;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players;

namespace SidiBarrani.Training;

/// <summary>
/// A round that networks bid and play, choice by choice: at a table, or as it goes on after an answer that the learner wants to know about.
/// </summary>
/// <param name="round">The round.</param>
/// <param name="seats">Who sits where: the learner, or somebody else by number.</param>
/// <param name="number">Which deal it is, for those who let it be played more than once.</param>
public sealed class PracticeRound(Playout round, int[] seats, int number = 0)
{
    public const int Learner = -1;

    // The question this round answers, and for which of its answers; null at a table.
    private readonly Memory? question;
    private readonly int tried;

    private PracticeRound(PracticeRound before, Memory question, int tried)
        : this(before.Round.Copy(), before.Seats, before.Number)
    {
        this.question = question;
        this.tried = tried;
        Round.Say(question.Answers[tried]);
    }

    public Playout Round { get; } = round;

    public int Number { get; } = number;

    /// <summary>Played at a table, and not only to find out what an answer would bring.</summary>
    public bool IsMain => question is null;

    public int WhoIsAsked => SitsAt(Round.Asked);

    /// <summary>What may be said, as long as it is the bidding.</summary>
    public IReadOnlyList<Answer> Calls { get; private set; } = [];

    /// <summary>What may be played afterwards.</summary>
    public CardSet Cards { get; private set; }

    private int[] Seats { get; } = seats;

    public int SitsAt(Seat seat) => Seats[seat.Number];

    /// <summary>Goes on to the next choice: a card that has to be played is none. Says whether there is one.</summary>
    public bool GoOn()
    {
        if (Round.IsBidding)
        {
            // Even the last bid leaves something to say: in the bidding there is always more than one answer.
            Calls = [.. Round.Bidding.Allowed()];

            return true;
        }

        while (!Round.IsOver)
        {
            Cards = Round.Cards;

            if (Cards.Count > 1)
            {
                return true;
            }

            Round.Say(Answer.Play(Cards.First));
        }

        return false;
    }

    /// <summary>Remembers the present choice to learn from it, and begins a round for each of the answers.</summary>
    public PracticeRound[] AskAbout(short[] seen, IReadOnlyList<Answer> answers)
    {
        Memory memory = new(seen, Holders(), Round.Asked, answers);
        PracticeRound[] rounds = new PracticeRound[answers.Count];

        for (int i = 0; i < rounds.Length; i++)
        {
            rounds[i] = new PracticeRound(this, memory, i);
        }

        return rounds;
    }

    /// <summary>After the end: the question, if this was the last answer that was still unknown.</summary>
    public Memory? Settle() => question is not null && question.Note(tried, Round.GainOf(question.Seat.Team)) ? question : null;

    private byte[] Holders()
    {
        byte[] holders = new byte[Card.Count];
        Seat own = Round.Asked;

        for (Seat seat = own.Next; seat != own; seat = seat.Next)
        {
            for (CardSet hand = Round.HandOf(seat); !hand.IsEmpty; hand = hand.Rest())
            {
                holders[hand.First.Number] = (byte)seat.StepsAfter(own);
            }
        }

        return holders;
    }
}
