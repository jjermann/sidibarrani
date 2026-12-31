using System;
using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rooms;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Players;

/// <summary>
/// Guesses the hidden cards many times, plays every guess to the end and takes the answer with the best average result, as
/// it would be written down. Needs no training and copes with all settings.
/// </summary>
public sealed class SearchPlayer(AiSettings settings, Random random) : IPlayer
{
    private const int GuessesForBidding = 60;
    private const double PointsAsTieBreak = 0.002;

    // What a careless player does not notice, in card points per round.
    private const int NearlyAsGood = 15;

    // Whoever bids knows more about their hand than a guess does, so doubling needs more than an even chance.
    private const double SureEnoughForSidi = 0.7;
    private const double SureEnoughForBarrani = 0.75;

    private AiSettings Settings { get; } = settings;

    private Random Random { get; } = random;

    public Answer Decide(GameView view) =>
        view.Allowed.Count == 1 ? view.Allowed[0]
        : view.Question == Question.PlayCard ? ChooseCard(view)
        : ChooseCall(view);

    private Answer ChooseCard(GameView view)
    {
        HiddenHands hidden = new(view, Settings.Memory, Random);
        CardPlay known = Replay(view);
        double[] totals = new double[view.Allowed.Count];

        for (int i = 0; i < Settings.DealsPerCard; i++)
        {
            CardPlay guess = known;
            Assume(ref guess, view, hidden.Guess(Random));

            for (int option = 0; option < totals.Length; option++)
            {
                CardPlay play = guess;
                play.Play(view.Allowed[option].Card!.Value);
                totals[option] += Worth(view, view.HighestBid!.Value, view.HighestBidBy!.Value, view.Doubled, Playout.ToTheEnd(play, Random));
            }
        }

        bool isCareless = Random.Next(100) < Settings.Carelessness;
        double enough = totals.Max() - (isCareless ? Scoring.Written(view.Rules, NearlyAsGood) * Settings.DealsPerCard : 0);
        List<Answer> good = [.. view.Allowed.Where((_, option) => totals[option] >= enough)];

        return good[Random.Next(good.Count)];
    }

    /// <summary>The own bid with the best average result if that beats leaving things as they are; doubling only when sure enough.</summary>
    private Answer ChooseCall(GameView view)
    {
        HiddenHands hidden = new(view, Settings.Memory, Random);
        List<CardSet[]> guesses = [.. Enumerable.Range(0, GuessesForBidding).Select(_ => hidden.Guess(Random))];
        Dictionary<GameType, List<CardPlay>> own = view.Allowed
            .Where(answer => answer.Bid is not null)
            .Select(answer => answer.Bid!.Value.Type)
            .Distinct()
            .ToDictionary(type => type, type => Outcomes(view, type, view.Seat, guesses));
        List<CardPlay> present = view.HighestBid is { } bid ? Outcomes(view, bid.Type, view.HighestBidBy!.Value, guesses) : [];

        double chance = present.Count == 0 ? 0 : present.Count(play => Worth(view, view.HighestBid!.Value, view.HighestBidBy!.Value, view.Doubled, play) > 0) / (double)present.Count;
        double unchanged = present.Count == 0 ? 0 : present.Average(play => Worth(view, view.HighestBid!.Value, view.HighestBidBy!.Value, view.Doubled, play));

        if (view.Allowed.Contains(Answer.Barrani))
        {
            return chance >= SureEnoughForBarrani ? Answer.Barrani : Answer.Nothing;
        }

        if (view.Allowed.Contains(Answer.Sidi) && chance >= SureEnoughForSidi)
        {
            return Answer.Sidi;
        }

        Answer passing = view.Allowed.Contains(Answer.Pass) ? Answer.Pass : Answer.Nothing;
        Answer best = view.Allowed.Where(answer => answer.Bid is not null).DefaultIfEmpty(passing).MaxBy(ValueOfBid);

        return best != passing && ValueOfBid(best) > unchanged ? best : passing;

        double ValueOfBid(Answer answer) =>
            answer.Bid is { } bid ? own[bid.Type].Average(play => WorthOfOwnBid(view, bid, play)) : double.MinValue;
    }

    // A bid that fails is usually doubled by the others.
    private static double WorthOfOwnBid(GameView view, Bid bid, CardPlay play)
    {
        double plain = Worth(view, bid, view.Seat, Doubling.None, play);

        return plain < 0 && view.Rules.Doubling != Doubling.None ? Worth(view, bid, view.Seat, Doubling.Sidi, play) : plain;
    }

    private List<CardPlay> Outcomes(GameView view, GameType type, Seat bidder, List<CardSet[]> guesses)
    {
        Seat first = view.Rules.FirstCard == FirstCard.Opener ? view.Opener : bidder;

        return [.. guesses.Select(hands =>
        {
            CardSet[] all = [.. hands];
            all[view.Seat.Number] = CardSet.Of(view.Hand);

            return Playout.ToTheEnd(new CardPlay(view.Rules, type, all, first), Random);
        })];
    }

    // What the own team writes down more than the other one; card points only decide between equals.
    private static double Worth(GameView view, Bid bid, Seat bidBy, Doubling doubled, CardPlay play)
    {
        TeamPoints score = Scoring.Of(view.Rules, bid, bidBy, doubled, play.Outcome).Score;
        Team own = view.Seat.Team;

        return score.Of(own) - score.Of(own.Other) + (PointsAsTieBreak * play.Points.Of(own));
    }

    private static CardPlay Replay(GameView view)
    {
        CardPlay play = new(view.Rules, view.HighestBid!.Value.Type, new CardSet[Seat.Count], view.Tricks.Count > 0 ? view.Tricks[0].Leader : view.CurrentTrick?.Leader ?? view.Seat);

        foreach (Card card in view.Tricks.Concat(view.CurrentTrick is { } current ? [current] : []).SelectMany(trick => trick.Cards))
        {
            play.Play(card);
        }

        return play;
    }

    private static void Assume(ref CardPlay play, GameView view, CardSet[] hidden)
    {
        foreach (Seat seat in Seat.All)
        {
            play.Assume(seat, seat == view.Seat ? CardSet.Of(view.Hand) : hidden[seat.Number]);
        }
    }
}
