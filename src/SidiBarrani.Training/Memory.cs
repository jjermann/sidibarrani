using System.Threading;
using SidiBarrani.Game.Rounds;

namespace SidiBarrani.Training;

/// <summary>
/// A question to learn from: what the seat saw, who really held the hidden cards, and what two different calls brought on the same deal. The
/// luck of the deal is the same for both, so the difference tells what the calls are worth. At the end of a bidding nothing is said any more;
/// then only the hidden hands are to be learned.
/// </summary>
/// <param name="Sight">What the seat saw.</param>
/// <param name="Holders">For every card which of the other seats held it, 1 to 3, or 0 if it was not hidden.</param>
/// <param name="Seat">Who was asked.</param>
/// <param name="First">What was said, or null at the end of the bidding.</param>
/// <param name="Second">What could have been said as well.</param>
public sealed record Memory(short[] Sight, byte[] Holders, Seat Seat, Answer? First, Answer? Second)
{
    private int outcomes;

    /// <summary>What the round brought after the first call.</summary>
    public float GainOfFirst { get; private set; }

    /// <summary>What it would have brought after the second.</summary>
    public float GainOfSecond { get; private set; }

    /// <summary>Notes what a round brought that went on with one of the calls. Says whether both are known now.</summary>
    public bool Note(float gain, bool isFirst)
    {
        if (isFirst)
        {
            GainOfFirst = gain;
        }
        else
        {
            GainOfSecond = gain;
        }

        return Interlocked.Increment(ref outcomes) == 2;
    }
}
