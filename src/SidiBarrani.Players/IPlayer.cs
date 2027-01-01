using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;

namespace SidiBarrani.Players;

/// <summary>Answers the questions of one seat. Of the game it only ever gets the view, so it cannot know more than a person.</summary>
public interface IPlayer
{
    Answer Decide(GameView view);
}
