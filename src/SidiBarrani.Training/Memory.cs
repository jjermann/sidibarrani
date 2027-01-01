using System.Collections.Generic;
using System.Threading;
using SidiBarrani.Game.Rounds;

namespace SidiBarrani.Training;

/// <summary>
/// A question to learn from: what the seat saw, who really held the hidden cards, and what each of several answers brought on the same
/// deal. The luck of the deal is the same for all of them, so the differences tell what the answers are worth.
/// </summary>
/// <param name="sight">What the seat saw.</param>
/// <param name="holders">For every card which of the other seats held it, 1 to 3, or 0 if it was not hidden.</param>
/// <param name="seat">Who was asked.</param>
/// <param name="answers">What is compared.</param>
public sealed class Memory(short[] sight, byte[] holders, Seat seat, IReadOnlyList<Answer> answers)
{
    private int unknown = answers.Count;

    public short[] Sight { get; } = sight;

    public byte[] Holders { get; } = holders;

    public Seat Seat { get; } = seat;

    public IReadOnlyList<Answer> Answers { get; } = answers;

    public bool IsAboutCards => Answers[0].Kind == AnswerKind.Card;

    /// <summary>What the round brought after each answer.</summary>
    public float[] Gains { get; } = new float[answers.Count];

    /// <summary>Notes what a round brought that went on with one of the answers. Says whether that is known of all of them now.</summary>
    public bool Note(int answer, float gain)
    {
        Gains[answer] = gain;

        return Interlocked.Decrement(ref unknown) == 0;
    }
}
