using System.Collections.Generic;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;

namespace SidiBarrani.Players;

/// <summary>Answers the questions of one seat. Of the game it only ever gets the view, so it cannot know more than a person.</summary>
public interface IPlayer
{
    Answer Decide(GameView view);

    /// <summary>
    /// Decides in small steps: null as long as it still thinks, the answer at last. In between somebody who has only one thread can do
    /// something else. Whoever does not think knows the answer at once.
    /// </summary>
    IEnumerable<Answer?> Think(GameView view) => [Decide(view)];
}
