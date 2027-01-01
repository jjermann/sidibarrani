using System;
using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Players;

/// <summary>
/// A round that goes on in the mind, by the same rules as the real one but without a new state and four views for every answer: whoever
/// thinks goes on with guessed hands in it, training plays it millions of times. What a seat may know of it is decided in
/// <see cref="Sight"/>.
/// </summary>
public sealed class Playout
{
    private readonly CardSet[] dealt;
    private readonly List<Step> calls;
    private readonly short[]?[] contracts;
    private RememberedPlay tricks;

    public Playout(RuleSet rules, TeamPoints score, Seat opener, IEnumerable<CardSet> dealt)
        : this(rules, score, opener, [.. dealt], Bidding.Start(rules, opener), [], new short[]?[Seat.Count], default)
    {
    }

    private Playout(
        RuleSet rules,
        TeamPoints score,
        Seat opener,
        CardSet[] dealt,
        Bidding bidding,
        List<Step> calls,
        short[]?[] contracts,
        RememberedPlay tricks)
    {
        Rules = rules;
        Score = score;
        Opener = opener;
        Bidding = bidding;
        this.dealt = dealt;
        this.calls = calls;
        this.contracts = contracts;
        this.tricks = tricks;
    }

    public RuleSet Rules { get; }

    /// <summary>The score before the round.</summary>
    public TeamPoints Score { get; }

    public Seat Opener { get; }

    public Bidding Bidding { get; private set; }

    /// <summary>Everything that was said aloud.</summary>
    public IReadOnlyList<Step> Calls => calls;

    /// <summary>The tricks as they stand, once the bidding is over and somebody has bid.</summary>
    public RememberedPlay Tricks => tricks;

    public bool IsBidding => !Bidding.IsOver;

    public bool HasContract => !IsBidding && Bidding.Highest is not null;

    public bool IsOver => !IsBidding && (!HasContract || tricks.Play.IsOver);

    public Seat Asked => IsBidding ? Bidding.Asked : tricks.Play.Turn;

    /// <summary>The cards that may be played now, once there are tricks.</summary>
    public CardSet Cards => tricks.Play.Allowed();

    /// <summary>What the seat that is asked may answer.</summary>
    public IEnumerable<Answer> Allowed => IsBidding ? Bidding.Allowed() : Cards.ToList().Select(Answer.Play);

    /// <summary>How the round ended, or null if nobody has bid.</summary>
    public RoundResult? Result =>
        HasContract ? Scoring.Of(Rules, Bidding.Highest!.Value, Bidding.HighestBy, Bidding.Doubled, tricks.Play.Outcome) : null;

    /// <summary>The round as a seat sees it: the hidden hands are empty until somebody assumes them.</summary>
    public static Playout Of(GameView view)
    {
        IReadOnlyList<Trick> played = view.CurrentTrick is { } open ? [.. view.Tricks, open] : view.Tricks;
        CardSet own = played.Where(trick => view.Seat.StepsAfter(trick.Leader) < trick.Cards.Count)
            .Aggregate(CardSet.Of(view.Hand), (hand, trick) => hand.With(trick.Cards[view.Seat.StepsAfter(trick.Leader)]));
        Playout round = new(view.Rules, view.Score, view.Opener, Seat.All.Select(seat => seat == view.Seat ? own : CardSet.Empty));

        foreach (Step call in view.Calls)
        {
            round.StaySilentUntil(() => round.Allows(call));
            round.Call(call.Seat, call.Answer);
        }

        round.StaySilentUntil(() => round.Bidding.IsOver || (round.Bidding.Question == view.Question && round.Bidding.Asked == view.Seat));

        foreach (Card card in played.SelectMany(trick => trick.Cards))
        {
            round.tricks.Add(card);
        }

        return round;
    }

    /// <summary>The same once more, to go on in another way.</summary>
    public Playout Copy() => With(dealt);

    /// <summary>The same round, if the cards that are still hidden from a seat were held like this.</summary>
    public Playout Assume(Seat own, IReadOnlyList<CardSet> hidden)
    {
        // As long as nothing is played, the hands are what was dealt.
        Playout copy = With(IsBidding ? [.. hidden.Select((hand, seat) => seat == own.Number ? dealt[seat] : hand)] : dealt);

        foreach (Seat seat in Seat.All)
        {
            if (seat != own && !IsBidding)
            {
                copy.tricks.Assume(seat, hidden[seat.Number]);
            }
        }

        return copy;
    }

    /// <summary>The hand of a seat at the beginning of the round.</summary>
    public CardSet DealtTo(Seat seat) => dealt[seat.Number];

    /// <summary>What a seat holds now.</summary>
    public CardSet HandOf(Seat seat) => IsBidding ? dealt[seat.Number] : tricks.Play.HandOf(seat);

    /// <summary>What a seat keeps in sight of the bidding during the tricks.</summary>
    public short[] ContractFor(Seat seat)
    {
        if (contracts[seat.Number] is not { } seen)
        {
            Sight sight = new();
            sight.LookAtContract(this, seat);
            seen = sight.Packed();
            contracts[seat.Number] = seen;
        }

        return seen;
    }

    /// <summary>Lets the seat that is asked make a call, or play a card.</summary>
    public void Say(Answer answer)
    {
        if (answer.Card is { } card)
        {
            tricks.Add(card);
        }
        else
        {
            Call(Bidding.Asked, answer);
        }
    }

    /// <summary>What the round has changed for a team at its end; nothing if nobody has bid.</summary>
    public float GainOf(Team team) => Result is { } result ? WinChance.GainOf(Rules, Score, result, team) : 0;

    // What is seen of the bidding stays the same for all tricks, whoever holds the cards: that is worth sharing.
    private Playout With(CardSet[] hands) =>
        new(Rules, Score, Opener, hands, Bidding, IsBidding ? [.. calls] : calls, IsBidding ? new short[]?[Seat.Count] : contracts, tricks);

    private void Call(Seat seat, Answer call)
    {
        Bidding = Bidding.With(seat, call);

        if (call != Answer.Nothing)
        {
            calls.Add(new Step(seat, call));
        }

        if (HasContract)
        {
            tricks = new RememberedPlay(new CardPlay(Rules, Bidding.Highest!.Value.Type, dealt, Bidding.FirstLeader!.Value));
        }
    }

    private bool Allows(Step call) =>
        (call.Seat == Bidding.Asked ? Bidding.Allowed() : Bidding.AllowedEarly(call.Seat)).Contains(call.Answer);

    // Nobody hears a "nothing": it was said wherever the next call would not be possible otherwise.
    private void StaySilentUntil(Func<bool> isPossible)
    {
        while (!isPossible())
        {
            Say(Answer.Nothing);
        }
    }
}
