using System;
using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Rooms.Screens;

public static class RoomScreenMapper
{
    // Suits in alternating colours from left to right.
    private static readonly Suit[] SuitOrder = [Suit.Spades, Suit.Hearts, Suit.Clubs, Suit.Diamonds];

    /// <summary>
    /// What one person sees. Of a running game that is made from <see cref="GameView"/> alone and therefore never more than their seat may
    /// know. How long the table still waits is no part of the game, so <see cref="RoomHost"/> adds it.
    /// </summary>
    public static RoomScreen Map(Room room, Guid person, TimeSpan? left)
    {
        Seat? me = room.SeatOf(person);
        GameView? game = room.ViewFor(person);
        List<SeatScreen> seats = [.. Seat.All.Select(seat => MapSeat(room, person, seat, game)).OrderBy(seat => seat.Place)];

        return new RoomScreen
        {
            Code = room.Code,
            IsShared = room.IsShared,
            IsListed = room.IsListed,
            Rules = room.Rules,
            Preset = room.Rules.Preset,
            RulesBy = room.RulesBy.Id == person ? null : room.RulesBy.Name,
            HasNewRules = room.Game is { } last && last.Rules != room.Rules,
            Pace = room.Pace,
            CountAlongBy = room.CountAlongBy.Id == person ? null : room.CountAlongBy.Name,
            IsPlaying = room.IsPlaying,
            IsSeated = me is not null,
            IsReady = seats.Any(seat => seat.IsMe && seat.IsReady),
            CanSetUp = room.AgainstSettingUp(person) is null,
            CanGetReady = room.AgainstGettingReady(person) is null,
            CanInvite = room.AgainstInviting(person) is null,
            WaitingFor = [.. room.NotReady.Where(seat => seat != me).Select(seat => room.HolderOf(seat)?.Name).OfType<string>()],
            Seats = seats,
            Table = game is null ? null : MapTable(game, room.HasFullTrick, room.Pace.CountAlong, left),
        };
    }

    private static SeatScreen MapSeat(Room room, Guid person, Seat seat, GameView? game)
    {
        Holder? holder = room.HolderOf(seat);
        Seat? me = room.SeatOf(person);
        GameView? bidding = game is { Question: not (Question.PlayCard or Question.None) } ? game : null;

        return new SeatScreen
        {
            Seat = seat,
            Place = PlaceOf(seat, me ?? new Seat(0)),
            IsFree = holder is null,
            Name = holder?.Name ?? room.AiNameOf(seat),
            IsMe = seat == me,
            IsPresent = holder is null or { IsPresent: true },
            IsReady = room.IsReady(seat),
            HasStandIn = holder is not null && room.AiOf(seat) is not null,
            IsNew = room.IsNew(seat),
            IsAsked = game?.Asked == seat,
            Level = room.Levels[seat.Number],
            LastCall = CallsOf(bidding, seat).LastOrDefault(),
            LastBid = bidding?.Calls.LastOrDefault(call => call.Seat == seat && call.Answer.Bid is not null).Answer.Bid,
            PlaysFirst = bidding is not null && bidding.FirstLeader == seat,
            CanSit = room.AgainstSitting(person, seat) is null,
            IsLeftByMe = room.LeftBy(person) == seat && room.AgainstSitting(person, seat) is null,
            CanClear = room.AgainstClearing(person, seat) is null,
            CanStandIn = room.AgainstStandIn(person, seat) is null,
        };
    }

    private static TableScreen MapTable(GameView game, bool hasFullTrick, bool countsAlong, TimeSpan? left)
    {
        List<Trick> away = [.. hasFullTrick ? game.Tricks.SkipLast(1) : game.Tricks];
        bool isResultWaiting = game.Question == Question.None && hasFullTrick;

        return new TableScreen
        {
            Score = Split(game, isResultWaiting ? game.Score.Minus(game.Results[^1]!.Score) : game.Score),
            Target = game.Target,
            Moment = game.Moment,
            Question = game.Question,
            IsMyTurn = game.Asked == game.Seat,
            MillisecondsLeft = game.Question == Question.SidiOrNothing ? (int?)left?.TotalMilliseconds : null,
            Contract = MapContract(game),
            Count = countsAlong ? MapCount(game) : null,
            Hand = [.. Sorted(game.Hand).Select(card => new HandCard(card.Code, NumberOf(game, Answer.Play(card))))],
            Trick = MapTrick(game, hasFullTrick ? game.Tricks[^1] : game.CurrentTrick),
            IsTrickFull = hasFullTrick,
            LastTrick = MapTrick(game, away.LastOrDefault()),
            Pass = NumberOf(game, Answer.Pass),
            Nothing = NumberOf(game, Answer.Nothing),
            Sidi = NumberOf(game, Answer.Sidi),
            Barrani = NumberOf(game, Answer.Barrani),
            Bids = MapBids(game),
            Result = game.Question == Question.None && !isResultWaiting ? MapResult(game) : null,
        };
    }

    private static IEnumerable<CallScreen> CallsOf(GameView? bidding, Seat seat) =>
        (bidding?.Calls ?? [])
            .Select((call, index) => (call.Seat, Call: new CallScreen(index + 1, call.Answer.Kind)))
            .Where(call => call.Seat == seat)
            .Select(call => call.Call);

    private static ContractScreen? MapContract(GameView game)
    {
        Seat? doubledBy = game.Calls
            .Where(call => call.Answer.Kind is AnswerKind.Sidi or AnswerKind.Barrani)
            .Select(call => (Seat?)call.Seat)
            .LastOrDefault();

        return game.HighestBid is { } bid
            ? new ContractScreen(
                bid,
                PlaceOf(game.HighestBidBy!.Value, game.Seat),
                game.Doubled,
                doubledBy is { } seat ? PlaceOf(seat, game.Seat) : null)
            : null;
    }

    // Only what lay open on the table is played once more, without any hand: so it tells nothing that somebody has not seen.
    private static CountScreen MapCount(GameView game)
    {
        if (game.Question is not (Question.PlayCard or Question.None) || game.HighestBid is not { } bid)
        {
            return new CountScreen(default, TrumpsLeft: null, IsMade: null);
        }

        List<Card> played = [.. game.Tricks.SelectMany(trick => trick.Cards), .. game.CurrentTrick?.Cards ?? []];
        CardPlay play = new(game.Rules, bid.Type, new CardSet[Seat.Count], game.FirstLeader!.Value);

        foreach (Card card in played)
        {
            play.Play(card);
        }

        return new CountScreen(
            Split(game, Scoring.CardPointsOf(game.Rules, bid, play.Outcome)),
            bid.Type.HasTrump ? CardSet.AllOf((Suit)bid.Type).Except(CardSet.Of(played)).Count : null,
            Scoring.IsMade(game.Rules, bid, game.HighestBidBy!.Value, play.Outcome));
    }

    private static List<TrickCard> MapTrick(GameView game, Trick? trick) =>
        trick is null
            ? []
            : [.. trick.Cards.Select((card, index) =>
            {
                Seat seat = new((trick.Leader.Number + index) % Seat.Count);

                return new TrickCard(card.Code, PlaceOf(seat, game.Seat), seat == trick.BestBy);
            })];

    private static BidChoice? MapBids(GameView game)
    {
        List<BidStep> steps =
        [
            .. from answer in game.PossibleBids
               let bid = answer.Bid!.Value
               group new TypedAnswer(bid.Type, answer.Number) by bid.Points into step
               select new BidStep(step.Key, [.. step]),
        ];

        return steps.Count == 0
            ? null
            : new BidChoice
            {
                Steps = steps,
                StartWith = (GameType)game.Hand.GroupBy(card => card.Suit).MaxBy(cards => cards.Count())!.Key,
            };
    }

    private static ResultScreen MapResult(GameView game)
    {
        RoundResult? result = game.Results[^1];

        return new ResultScreen
        {
            IsMade = result?.IsMade ?? false,
            IsRoundWon = result?.Winner == game.Seat.Team,
            Lines = result is null
                ? []
                : [.. Scoring.LinesOf(game.Rules, result).Select(line => new ResultLine(line.Kind, Split(game, line.Points)))],
            Written = Split(game, result?.Score ?? default),
            HasWon = game.Winner is { } winner ? winner == game.Seat.Team : null,
        };
    }

    private static Place PlaceOf(Seat seat, Seat me) => (Place)seat.StepsAfter(me);

    private static UsAndThem Split(GameView game, TeamPoints points) => new(points.Of(game.Seat.Team), points.Of(game.Seat.Team.Other));

    private static int? NumberOf(GameView game, Answer answer) => game.Allowed.Contains(answer) ? answer.Number : null;

    private static IEnumerable<Card> Sorted(IReadOnlyList<Card> hand) =>
        hand.OrderBy(card => Array.IndexOf(SuitOrder, card.Suit)).ThenBy(card => card.Rank);
}
