using System;
using System.Numerics;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Players;

/// <summary>
/// Tells how open hands will end: plays the first tricks by common sense and works out the last ones exactly. That is quick and true to
/// what good players make of the same hands at the table, see docs/training.md.
/// </summary>
/// <param name="exactTricks">How many tricks before the end it stops playing and works out the rest.</param>
public sealed class Foresight(int exactTricks)
{
    private const int TricksPerRound = 9;
    private const int TableBits = 14;

    private PerfectPlay Perfect { get; } = new(TableBits);

    /// <summary>Necessary for every new deal: about one deal it remembers what it has worked out.</summary>
    public void Forget() => Perfect.Forget();

    public Outcome EndOf(CardPlay play)
    {
        CardPlay current = play;

        while (TricksPerRound - current.Tricks > exactTricks)
        {
            current.Play(CommonSense.Pick(current));
        }

        int first = Perfect.PointsOfFirst(current);
        int own = Math.Clamp(first, 0, CardValues.AllPoints);

        // Whoever has taken all tricks alone so far is expected to go on like that.
        bool isAlone = current.Tricks > 0 && BitOperations.PopCount((uint)current.Winners) == 1;
        int winners = own == first ? 0b1111 : isAlone ? current.Winners : first < 0 ? 0b1010 : 0b0101;

        return new Outcome(new TeamPoints(own, CardValues.AllPoints - own), winners);
    }
}
