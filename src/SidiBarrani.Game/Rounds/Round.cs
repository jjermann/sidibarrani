using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Game.Rounds;

/// <summary>
/// One deal from the first bid to the last trick. At any time exactly one seat is asked, until the round is over; its answer
/// leads to the next state. The round knows neither who answers nor how long that takes.
/// </summary>
public sealed record Round
{
    private readonly CardPlay play;

    private Round(RuleSet rules, Deal deal, Seat opener)
    {
        Rules = rules;
        Deal = deal;
        Opener = opener;
        Bidding = Bidding.Start(rules, opener);
    }

    public RuleSet Rules { get; }

    public Deal Deal { get; }

    public Seat Opener { get; }

    public Bidding Bidding { get; private init; }

    public ImmutableArray<Step> Steps { get; private init; } = [];

    public RoundResult? Result { get; private init; }

    public bool IsOver { get; private init; }

    public Question Question => IsOver ? Question.None : Bidding.IsOver ? Question.PlayCard : Bidding.Question;

    public Seat Asked => Bidding.IsOver ? play.Turn : Bidding.Asked;

    /// <summary>Who plays the first card, or would if the bidding ended now; null as long as that depends on a first bid.</summary>
    public Seat? FirstLeader => Rules.FirstCard == FirstCard.Opener ? Opener : Bidding.Highest is null ? null : Bidding.HighestBy;

    /// <summary>The tricks as they stand. A copy: whoever wants to try something out can.</summary>
    public CardPlay Play => play;

    /// <summary>The last card played was the fourth of its trick.</summary>
    public bool IsTrickFull => play is { CardsInTrick: 0, Tricks: > 0 };

    public static Round Start(RuleSet rules, Deal deal, Seat opener) => new(rules, deal, opener);

    public CardSet HandOf(Seat seat) => Bidding.IsOver && Bidding.Highest is not null ? play.HandOf(seat) : Deal.Hands[seat.Number];

    /// <summary>What a seat may answer now: everything if it is asked, otherwise only what may be called out early.</summary>
    public IReadOnlyList<Answer> AllowedFor(Seat seat) =>
        IsOver ? []
        : Bidding.IsOver ? seat == play.Turn ? [.. play.Allowed().ToList().Select(Answer.Play)] : []
        : seat == Bidding.Asked ? [.. Bidding.Allowed()]
        : [.. Bidding.AllowedEarly(seat)];

    public Round With(Seat seat, Answer answer)
    {
        if (!AllowedFor(seat).Contains(answer))
        {
            throw new InvalidOperationException($"Seat {seat} cannot answer {answer} now.");
        }

        Round next = this with { Steps = Steps.Add(new Step(seat, answer)) };

        return Bidding.IsOver ? next.WithCard(answer.Card!.Value) : next.WithBidding(Bidding.With(seat, answer));
    }

    private Round WithBidding(Bidding bidding)
    {
        if (!bidding.IsOver)
        {
            return this with { Bidding = bidding };
        }

        if (bidding.Highest is not { } bid)
        {
            return this with { Bidding = bidding, IsOver = true };
        }

        Round play = this with { Bidding = bidding };

        return new Round(this, bidding, new CardPlay(Rules, bid.Type, Deal.Hands, play.FirstLeader!.Value));
    }

    private Round WithCard(Card card)
    {
        CardPlay next = play;
        next.Play(card);

        return new Round(this, Bidding, next);
    }

    // `with` cannot set the private field of the running tricks; this is the one place that does.
    private Round(Round before, Bidding bidding, CardPlay play)
    {
        Rules = before.Rules;
        Deal = before.Deal;
        Opener = before.Opener;
        Steps = before.Steps;
        Bidding = bidding;
        this.play = play;
        IsOver = play.IsOver;
        Result = play.IsOver ? Scoring.Of(Rules, bidding.Highest!.Value, bidding.HighestBy, bidding.Doubled, play.Outcome) : null;
    }
}
