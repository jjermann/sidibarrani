using System.Collections.Generic;
using System.Linq;
using System.Threading;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Training;

/// <summary>A bidding of networks, question by question, and what the learner will know about its calls at the end.</summary>
/// <param name="round">The round.</param>
/// <param name="deal">Its cards.</param>
/// <param name="seats">Who sits where.</param>
/// <param name="memories">The questions whose outcome this round will tell, and for which of their two calls.</param>
public sealed class PracticeRound(Playout round, PracticeDeal deal, int[] seats, IEnumerable<(Memory Memory, bool IsFirst)> memories)
{
    public const int Learner = -1;

    private static readonly ThreadLocal<Sight> Eyes = new(() => new Sight());

    private readonly List<(Memory Memory, bool IsFirst)> memories = [.. memories];

    /// <summary>Played at a table, and not only to find out what another call would have brought.</summary>
    public bool IsMain { get; init; }

    public Playout Round { get; } = round;

    /// <summary>What the seat that is asked sees.</summary>
    public short[] Seen { get; private set; } = [];

    /// <summary>What it may say.</summary>
    public IReadOnlyList<Answer> Allowed { get; private set; } = [];

    public int WhoIsAsked => SitsAt(Round.Bidding.Asked);

    public int SitsAt(Seat seat) => seats[seat.Number];

    /// <summary>Looks at the next question with the eyes of the seat that is asked. Says whether there is one.</summary>
    public bool GoOn()
    {
        if (Round.Bidding.IsOver)
        {
            return false;
        }

        // Even the last bid leaves something to say: in the bidding there is always more than one answer.
        Allowed = [.. Round.Bidding.Allowed()];
        Seen = SightOf(Round.Bidding.Asked);

        return true;
    }

    /// <summary>Remembers the present question to learn from it, and begins a second round that goes on with another call.</summary>
    public PracticeRound Branch(Answer call, Answer other)
    {
        Memory memory = new(Seen, HoldersFor(Round.Bidding.Asked), Round.Bidding.Asked, call, other);
        memories.Add((memory, true));
        PracticeRound branch = new(Round.Copy(), deal, seats, [(memory, false)]);
        branch.Round.Say(other);

        return branch;
    }

    /// <summary>
    /// After the end: the questions for which both outcomes are known now, and what the learner sees of the hidden hands.
    /// </summary>
    public IReadOnlyList<Memory> Settle()
    {
        Outcome end = Round.HasContract ? deal.EndOf(Round.Play) : default;
        IEnumerable<Memory> known = memories.Where(memory => memory.Memory.Note(Round.GainOf(memory.Memory.Seat.Team, end), memory.IsFirst))
            .Select(memory => memory.Memory);
        IEnumerable<Memory> readings = IsMain && Round.HasContract
            ? Seat.All.Where(seat => seats[seat.Number] == Learner)
                .Select(seat => new Memory(SightOf(seat), HoldersFor(seat), seat, null, null))
            : [];

        return [.. known, .. readings];
    }

    /// <summary>What is written down at the end, or null if nobody has bid.</summary>
    public RoundResult? Result() =>
        Round.HasContract
            ? Scoring.Of(Round.Rules, Round.Bidding.Highest!.Value, Round.Bidding.HighestBy, Round.Bidding.Doubled, deal.EndOf(Round.Play))
            : null;

    private short[] SightOf(Seat seat)
    {
        Eyes.Value!.Look(Round, seat);

        return Eyes.Value.Packed();
    }

    private byte[] HoldersFor(Seat own)
    {
        byte[] holders = new byte[Card.Count];

        for (Seat seat = own.Next; seat != own; seat = seat.Next)
        {
            for (CardSet hand = Round.DealtTo(seat); !hand.IsEmpty; hand = hand.Rest())
            {
                holders[hand.First.Number] = (byte)seat.StepsAfter(own);
            }
        }

        return holders;
    }
}
