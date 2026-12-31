using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Game.Games;

/// <summary>
/// Everything one seat knows, and nothing else: the only form in which a game reaches a browser, a search or a network.
/// Other hands, a "nothing" to the question about a Sidi, and times are not in it.
/// </summary>
public sealed record GameView
{
    public required RuleSet Rules { get; init; }

    public required Seat Seat { get; init; }

    public required TeamPoints Score { get; init; }

    public required int Target { get; init; }

    public required Team? Winner { get; init; }

    public required IReadOnlyList<RoundResult?> Results { get; init; }

    public required int RoundNumber { get; init; }

    public required Seat Opener { get; init; }

    /// <inheritdoc cref="Round.FirstLeader"/>
    public required Seat? FirstLeader { get; init; }

    public required IReadOnlyList<Card> Hand { get; init; }

    public required IReadOnlyList<Step> Calls { get; init; }

    public required Bid? HighestBid { get; init; }

    public required Seat? HighestBidBy { get; init; }

    public required Doubling Doubled { get; init; }

    public required IReadOnlyList<Trick> Tricks { get; init; }

    public required Trick? CurrentTrick { get; init; }

    public required Question Question { get; init; }

    public required Seat? Asked { get; init; }

    public required IReadOnlyList<Answer> Allowed { get; init; }

    /// <summary>The bids this seat could make if it were asked now: everybody can work them out while others think.</summary>
    public required IReadOnlyList<Answer> PossibleBids { get; init; }

    public required int Moment { get; init; }

    public static GameView Of(GameState game, Seat seat)
    {
        Round round = game.Round;
        List<Trick> tricks = TricksOf(round);
        bool isTrickOpen = tricks.Count > round.Play.Tricks;

        return new GameView
        {
            Rules = game.Rules,
            Seat = seat,
            Score = game.Score,
            Target = game.Target,
            Winner = game.Winner,
            Results = [.. game.Finished.Select(finished => finished.Result), .. round.IsOver ? [round.Result] : Enumerable.Empty<RoundResult?>()],
            RoundNumber = game.Finished.Count + 1,
            Opener = round.Opener,
            FirstLeader = round.FirstLeader,
            Hand = round.HandOf(seat).ToList(),
            Calls = [.. round.Steps.Where(step => step.Answer.Kind is not (AnswerKind.Card or AnswerKind.Nothing))],
            HighestBid = round.Bidding.Highest,
            HighestBidBy = round.Bidding.Highest is null ? null : round.Bidding.HighestBy,
            Doubled = round.Bidding.Doubled,
            Tricks = isTrickOpen ? tricks[..^1] : tricks,
            CurrentTrick = isTrickOpen ? tricks[^1] : null,
            Question = round.Question,
            Asked = round.IsOver ? null : round.Asked,
            Allowed = round.AllowedFor(seat),
            PossibleBids = [.. round.Bidding.BidsOf(seat)],
            Moment = game.Moment,
        };
    }

    private static List<Trick> TricksOf(Round round)
    {
        if (round.Bidding.Highest is not { } bid || !round.Bidding.IsOver)
        {
            return [];
        }

        CardPlay play = new(round.Rules, bid.Type, round.Deal.Hands, round.FirstLeader!.Value);
        List<Trick> tricks = [];

        foreach (Step[] steps in round.Steps.Where(step => step.Answer.Kind == AnswerKind.Card).Chunk(Seat.Count))
        {
            Seat leader = play.Turn;

            foreach (Step step in steps)
            {
                play.Play(step.Answer.Card!.Value);
            }

            tricks.Add(new Trick { Leader = leader, Cards = [.. steps.Select(step => step.Answer.Card!.Value)], BestBy = play.BestBy });
        }

        return tricks;
    }
}
