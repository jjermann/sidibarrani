using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rooms;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;

namespace SidiBarrani.Training;

/// <summary>
/// Deals played to the end by the search, in every game type and from every first leader. Whoever practises the bidding on
/// them learns at once what a bid would have brought, millions of times, without playing a card.
/// </summary>
public sealed class FinishedDeals
{
    private const int PlaysPerDeal = GameTypes.Count * Seat.Count;
    private const int BytesPerDeal = Card.Count + (PlaysPerDeal * 2);
    private const int GuessesPerCard = 25;

    // Points count as they are and a bid of 40 hardly matters: so the cards are played for as many points as possible.
    private static readonly RuleSet ForPoints = RuleSet.Published with
    {
        FirstCard = FirstCard.Opener,
        ElevenInUndenufe = ElevenInUndenufe.Six,
        Doubling = Doubling.None,
    };

    private readonly byte[] data;

    private FinishedDeals(byte[] data)
    {
        this.data = data;
    }

    public int Count => data.Length / BytesPerDeal;

    public static FinishedDeals Read(string file)
    {
        byte[] data = File.ReadAllBytes(file);

        // The file may still be growing.
        return new FinishedDeals(data[..(data.Length / BytesPerDeal * BytesPerDeal)]);
    }

    /// <summary>Adds deals to a file until time is up.</summary>
    public static int Produce(string file, CancellationToken timeIsUp)
    {
        using FileStream stream = new(file, FileMode.Append);
        Lock gate = new();
        int count = 0;

        Parallel.For(0, Environment.ProcessorCount, _ =>
        {
            SearchPlayer player = new(new AiSettings { DealsPerCard = GuessesPerCard }, Random.Shared);

            while (!timeIsUp.IsCancellationRequested)
            {
                byte[] record = Finish(Deal.Shuffled(Random.Shared), player);

                lock (gate)
                {
                    stream.Write(record);
                    count++;
                }
            }
        });

        return count;
    }

    public Seat OwnerOf(int deal, Card card) => new(data[(deal * BytesPerDeal) + card.Number]);

    public Outcome OutcomeOf(int deal, GameType type, Seat leader)
    {
        int at = (deal * BytesPerDeal) + Card.Count + (((int)type * Seat.Count) + leader.Number) * 2;

        return new Outcome(new TeamPoints(data[at], CardValues.AllPoints - data[at]), data[at + 1]);
    }

    private static byte[] Finish(Deal deal, SearchPlayer player)
    {
        IEnumerable<byte> owners = Enumerable.Range(0, Card.Count).Select(number => (byte)Seat.All.Single(seat => deal.Hands[seat.Number].Contains(new Card(number))).Number);
        IEnumerable<byte> outcomes =
            from type in GameTypes.All
            from leader in Seat.All
            let outcome = Play(deal, type, leader, player)
            from number in new[] { (byte)outcome.Points.First, (byte)outcome.Winners }
            select number;

        return [.. owners, .. outcomes];
    }

    private static Outcome Play(Deal deal, GameType type, Seat leader, SearchPlayer player)
    {
        GameState game = GameState.Start(ForPoints, deal, leader).With(leader, Answer.Say(new Bid(ForPoints.LowestBid, type)));

        while (!game.Round.IsOver)
        {
            Seat seat = game.Round.Asked;
            game = game.With(seat, game.Round.Bidding.IsOver ? player.Decide(GameView.Of(game, seat)) : Answer.Pass);
        }

        return game.Round.Play.Outcome;
    }
}
