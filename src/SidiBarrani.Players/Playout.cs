using System;
using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Players;

/// <summary>
/// A round played on in the mind, by the same rules as the real one but without a new state and four views for every answer: a search goes
/// on with guessed hands in it, training bids millions of times. What a seat may know of it is decided in <see cref="Networks.Sight"/>.
/// </summary>
public sealed class Playout
{
    private readonly CardSet[] dealt;
    private readonly List<Step> calls;
    private CardPlay play;

    public Playout(RuleSet rules, TeamPoints score, Seat opener, IReadOnlyList<CardSet> dealt)
        : this(rules, score, opener, dealt, Bidding.Start(rules, opener), [], default)
    {
    }

    private Playout(RuleSet rules, TeamPoints score, Seat opener, IEnumerable<CardSet> dealt, Bidding bidding, IEnumerable<Step> calls, CardPlay play)
    {
        Rules = rules;
        Score = score;
        Opener = opener;
        Bidding = bidding;
        this.dealt = [.. dealt];
        this.calls = [.. calls];
        this.play = play;
    }

    public RuleSet Rules { get; }

    /// <summary>The score before the round.</summary>
    public TeamPoints Score { get; }

    public Seat Opener { get; }

    public Bidding Bidding { get; private set; }

    /// <summary>Everything that was said aloud.</summary>
    public IReadOnlyList<Step> Calls => calls;

    /// <summary>The tricks as they stand, once the bidding is over and somebody has bid.</summary>
    public CardPlay Play => play;

    public bool HasContract => Bidding is { IsOver: true, Highest: not null };

    public Seat? FirstLeader => Rules.FirstCard == FirstCard.Opener ? Opener : Bidding.Highest is null ? null : Bidding.HighestBy;

    /// <summary>The round as a seat sees it: the hidden hands are empty until somebody assumes them.</summary>
    public static Playout Of(GameView view)
    {
        IReadOnlyList<Trick> tricks = view.CurrentTrick is { } open ? [.. view.Tricks, open] : view.Tricks;
        CardSet own = tricks.Where(trick => view.Seat.StepsAfter(trick.Leader) < trick.Cards.Count)
            .Aggregate(CardSet.Of(view.Hand), (hand, trick) => hand.With(trick.Cards[view.Seat.StepsAfter(trick.Leader)]));
        Playout round = new(view.Rules, view.Score, view.Opener, Seat.All.Select(seat => seat == view.Seat ? own : CardSet.Empty).ToList());

        foreach (Step call in view.Calls)
        {
            round.StaySilentUntil(() => round.Allows(call));
            round.Say(call.Seat, call.Answer);
        }

        round.StaySilentUntil(() => round.Bidding.IsOver || (round.Bidding.Question == view.Question && round.Bidding.Asked == view.Seat));

        foreach (Card card in tricks.SelectMany(trick => trick.Cards))
        {
            round.play.Play(card);
        }

        return round;
    }

    public Playout Copy() => new(Rules, Score, Opener, dealt, Bidding, calls, play);

    /// <summary>The same round, if the hidden cards were held like this.</summary>
    public Playout Assume(Seat own, IReadOnlyList<CardSet> hidden)
    {
        Playout copy = Copy();

        foreach (Seat seat in Seat.All.Where(seat => seat != own))
        {
            copy.dealt[seat.Number] = hidden[seat.Number];
            copy.play.Assume(seat, hidden[seat.Number]);
        }

        return copy;
    }

    /// <summary>The hand of a seat at the beginning of the round.</summary>
    public CardSet DealtTo(Seat seat) => dealt[seat.Number];

    /// <summary>Lets the seat that is asked make a call.</summary>
    public void Say(Answer call) => Say(Bidding.Asked, call);

    /// <summary>What the round changes for a team if its tricks end like this; nothing if nobody has bid.</summary>
    public float GainOf(Team team, Outcome outcome) =>
        Bidding.Highest is { } bid
            ? WinChance.GainOf(Rules, Score, Scoring.Of(Rules, bid, Bidding.HighestBy, Bidding.Doubled, outcome), team)
            : 0;

    private void Say(Seat seat, Answer call)
    {
        Bidding = Bidding.With(seat, call);

        if (call != Answer.Nothing)
        {
            calls.Add(new Step(seat, call));
        }

        if (HasContract)
        {
            play = new CardPlay(Rules, Bidding.Highest!.Value.Type, dealt, FirstLeader!.Value);
        }
    }

    private bool Allows(Step call) => (call.Seat == Bidding.Asked ? Bidding.Allowed() : Bidding.AllowedEarly(call.Seat)).Contains(call.Answer);

    // Nobody hears a "nothing": it was said wherever the next call would not be possible otherwise.
    private void StaySilentUntil(Func<bool> isPossible)
    {
        while (!isPossible())
        {
            Say(Answer.Nothing);
        }
    }
}
