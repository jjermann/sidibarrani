using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players;

namespace SidiBarrani.Training;

/// <summary>A <see cref="PlainPerson"/> in a duel: bids as they do, and leaves the cards to somebody who thinks.</summary>
public sealed class PlainPlayer(IPlayer cards) : IPlayer
{
    private IPlayer Cards { get; } = cards;

    public Answer Decide(GameView view) =>
        view.Question == Question.PlayCard ? Cards.Decide(view) : PlainPerson.CallOf(Playout.Of(view, strangers: []), view.Allowed);
}
