using System;
using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Game.Rounds;

public enum Question
{
    None,
    Speak,
    SidiOrNothing,
    BarraniOrNothing,
    PlayCard,
}

/// <summary>
/// The bidding of a round as a sequence of single questions. The order in which seats are asked, also about a Sidi out of
/// turn, is decided in <see cref="AskAfter"/> alone. See docs/architecture.md → One question at a time.
/// </summary>
public sealed record Bidding
{
    private Bidding(RuleSet rules, Seat opener)
    {
        Rules = rules;
        Opener = opener;
        Asked = opener;
        Question = Question.Speak;
    }

    public Seat Opener { get; }

    public Seat Asked { get; private init; }

    public Question Question { get; private init; }

    public Bid? Highest { get; private init; }

    public Seat HighestBy { get; private init; }

    public Doubling Doubled { get; private init; }

    public bool IsOver => Question == Question.None;

    /// <summary>Who plays the first card, or would if the bidding ended now; null as long as that depends on a first bid.</summary>
    public Seat? FirstLeader => Rules.FirstCard == FirstCard.Opener ? Opener : Highest is null ? null : HighestBy;

    private RuleSet Rules { get; }

    private int Spoken { get; init; }

    private int Passed { get; init; }

    private bool ChanceGiven { get; init; }

    private Seat OtherOpponent => HighestBy.Previous;

    public static Bidding Start(RuleSet rules, Seat opener) => new(rules, opener);

    /// <summary>What the seat that is asked may answer.</summary>
    public IEnumerable<Answer> Allowed() =>
        Question switch
        {
            Question.Speak => [Answer.Pass, .. CanSidi(Asked) ? [Answer.Sidi] : Array.Empty<Answer>(), .. BidsOf(Asked)],
            Question.SidiOrNothing => [Answer.Nothing, Answer.Sidi],
            Question.BarraniOrNothing => [Answer.Nothing, Answer.Barrani],
            _ => [],
        };

    /// <summary>What a seat may call out although somebody else is asked: people do that, an AI waits for its question.</summary>
    public IEnumerable<Answer> AllowedEarly(Seat seat) =>
        Question == Question.Speak && seat != Asked && seat == OtherOpponent && Rules.SidiChance != SidiChance.InTurn && CanSidi(seat)
            ? ChanceLiesAhead() && Asked == HighestBy.Next ? [Answer.Nothing, Answer.Sidi] : [Answer.Sidi]
        : Question == Question.BarraniOrNothing && seat == HighestBy.Partner && Asked == HighestBy ? [Answer.Barrani]
        : [];

    public Bidding With(Seat seat, Answer answer) =>
        answer.Kind switch
        {
            AnswerKind.Bid => (this with { Highest = answer.Bid, HighestBy = seat, Spoken = 0, ChanceGiven = false }).AskAfter(seat),
            AnswerKind.Pass => (this with { Spoken = Spoken + 1, Passed = Passed | (1 << seat.Number) }).AskAfter(seat),
            AnswerKind.Sidi when Rules.Doubling == Doubling.SidiAndBarrani =>
                this with { Doubled = Doubling.Sidi, Asked = HighestBy, Question = Question.BarraniOrNothing },
            AnswerKind.Sidi => Over() with { Doubled = Doubling.Sidi },
            AnswerKind.Barrani => Over() with { Doubled = Doubling.SidiAndBarrani },
            AnswerKind.Nothing when Question == Question.BarraniOrNothing =>
                seat == HighestBy ? this with { Asked = seat.Partner } : Over(),
            // "Nothing" to the question about a Sidi: whoever was to speak next does so, or still is if it was called early.
            _ => Question == Question.SidiOrNothing
                ? (this with { ChanceGiven = true }).Speak(NextToSpeak())
                : this with { ChanceGiven = true },
        };

    private Bidding AskAfter(Seat seat)
    {
        if (Highest is null)
        {
            return Spoken == Seat.Count ? Over() : Speak(seat.Next);
        }

        for (Seat next = seat.Next; next != HighestBy; next = next.Next)
        {
            if (!CanSidi(next) && !BidsOf(next).Any())
            {
                continue;
            }

            return ChanceIsBefore(next) ? this with { Asked = OtherOpponent, Question = Question.SidiOrNothing } : Speak(next);
        }

        return Over();
    }

    private Bidding Speak(Seat seat) => this with { Asked = seat, Question = Question.Speak };

    private Bidding Over() => this with { Question = Question.None };

    private Seat NextToSpeak() => Rules.SidiChance == SidiChance.UntilNextSpeaks ? HighestBy.Next : HighestBy.Partner;

    private bool ChanceIsBefore(Seat next) => !ChanceGiven && ChanceLiesAhead() && next == NextToSpeak();

    // The opponent who does not speak next gets a question of their own, if the settings allow a Sidi out of turn.
    private bool ChanceLiesAhead() =>
        !ChanceGiven
        && Rules.Doubling != Doubling.None
        && Rules.SidiChance switch
        {
            SidiChance.UntilNextSpeaks => Spoken == 0,
            SidiChance.UntilOwnPass => BidsOf(HighestBy.Partner).Any(),
            _ => false,
        };

    private bool CanSidi(Seat seat) =>
        Highest is not null
        && Rules.Doubling != Doubling.None
        && seat.Team != HighestBy.Team
        && (Rules.SidiChance != SidiChance.UntilNextSpeaks || Spoken == 0);

    /// <summary>The bids a seat could make if it were asked now.</summary>
    public IEnumerable<Answer> BidsOf(Seat seat)
    {
        bool isOut = IsOver || Doubled != Doubling.None
            || (Rules.AfterPassing == AfterPassing.OutForThisRound && (Passed & (1 << seat.Number)) != 0);
        int lowest = Highest?.Points ?? 0;

        return isOut
            ? []
            : from points in Rules.BidPoints()
              where points > lowest
              from type in GameTypes.All
              where Rules.NoTrumpGames || type.HasTrump
              select Answer.Say(new Bid(points, type));
    }
}
