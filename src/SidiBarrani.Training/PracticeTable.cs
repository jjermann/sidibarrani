using System;
using System.Collections.Generic;
using System.Linq;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Training;

/// <summary>
/// The bidding of one round on a finished deal, by the real rules. The deal is turned around the table and its suits are
/// exchanged: so one deal serves as 96 different ones, and no suit can get a meaning of its own.
/// </summary>
public sealed class PracticeTable
{
    private const float Ten = 10;

    private readonly FinishedDeals deals;
    private readonly int deal;
    private readonly int turn;
    private readonly int[] suits = [0, 1, 2, 3];

    public PracticeTable(FinishedDeals deals, RuleSet rules, Random random)
    {
        this.deals = deals;
        deal = random.Next(deals.Count);
        turn = random.Next(Seat.Count);
        random.Shuffle(suits);
        Game = GameState.Start(rules, TurnedDeal(), new Seat(random.Next(Seat.Count)));
    }

    public GameState Game { get; private set; }

    public Seat Asked => Game.Round.Asked;

    public bool IsOver => Game.Round.Bidding.IsOver;

    public GameView View => GameView.Of(Game, Asked);

    public void Say(Answer answer) => Game = Game.With(Asked, answer);

    /// <summary>What the first team would write down more than the second, in tens; nothing if nobody has bid.</summary>
    public float Difference()
    {
        Bidding bidding = Game.Round.Bidding;

        if (bidding.Highest is not { } bid)
        {
            return 0;
        }

        GameType type = bid.Type.HasTrump ? (GameType)Array.IndexOf(suits, (int)bid.Type) : bid.Type;
        Outcome outcome = Turned(deals.OutcomeOf(deal, type, new Seat((Game.Round.FirstLeader!.Value.Number - turn + Seat.Count) % Seat.Count)));
        TeamPoints score = Scoring.Of(Game.Rules, bid, bidding.HighestBy, bidding.Doubled, outcome).Score;

        return (score.First - score.Second) / (Game.Rules.Counting == Counting.Tens ? 1 : Ten);
    }

    private Deal TurnedDeal()
    {
        IEnumerable<Card> cards = Enumerable.Range(0, Card.Count).Select(number => new Card(number));

        return Deal.FromPack([.. cards
            .OrderBy(card => (deals.OwnerOf(deal, card).Number + turn) % Seat.Count)
            .Select(card => Card.Of((Suit)suits[(int)card.Suit], card.Rank))]);
    }

    private Outcome Turned(Outcome outcome)
    {
        int winners = (outcome.Winners << turn) | (outcome.Winners >> (Seat.Count - turn));

        return new Outcome(turn % 2 == 0 ? outcome.Points : new TeamPoints(outcome.Points.Second, outcome.Points.First), winners & 0b1111);
    }
}
