using System.Linq;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Players;

/// <summary>
/// Bids with a network that has learned in millions of rounds what comes of each answer; plays the cards by search. How it was
/// trained: Networks/bidding.md.
/// </summary>
public sealed class TrainedPlayer(Network bidding, SearchPlayer search) : IPlayer
{
    private Network Bidding { get; } = bidding;

    private SearchPlayer Search { get; } = search;

    public Answer Decide(GameView view) => view.Question == Question.PlayCard ? Search.Decide(view) : Best(view, Bidding.Values(BiddingSight.Of(view)));

    private static Answer Best(GameView view, float[] values) => view.Allowed.MaxBy(answer => values[answer.Number]);
}
