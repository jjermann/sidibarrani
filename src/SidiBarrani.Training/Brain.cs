using System.Collections.Generic;

namespace SidiBarrani.Training;

/// <summary>Somebody at the practice tables, who answers thousands of questions at once.</summary>
public interface IBrain
{
    /// <summary>What they expect of every call, round after round.</summary>
    /// <param name="asked">The rounds in which they are asked, for somebody who bids without a network.</param>
    /// <param name="sights">What they see in each of them.</param>
    float[] ValuesOfCalls(IReadOnlyList<PracticeRound> asked, SightBuffer sights);

    /// <inheritdoc cref="LearningNetwork.BestCards"/>
    byte[] BestCards(SightBuffer sights, long[] allowed);
}

/// <summary>Everything somebody has learned: one network for the bidding, one for the cards.</summary>
public sealed record Brain(LearningNetwork Bidding, LearningNetwork Cards) : IBrain
{
    public float[] ValuesOfCalls(IReadOnlyList<PracticeRound> asked, SightBuffer sights) => Bidding.Values(sights);

    public byte[] BestCards(SightBuffer sights, long[] allowed) => Cards.BestCards(sights, allowed);

    /// <summary>The same once more, to play while this one learns.</summary>
    public Brain Copy() => new(Bidding.Copy(), Cards.Copy());

    /// <inheritdoc cref="LearningNetwork.ExactCopy"/>
    public Brain ExactCopy() => new(Bidding.ExactCopy(), Cards.ExactCopy());

    /// <summary>Takes over what another one has learned.</summary>
    public void Follow(Brain other)
    {
        Bidding.Follow(other.Bidding);
        Cards.Follow(other.Cards);
    }

    /// <inheritdoc cref="LearningNetwork.Approach"/>
    public void Approach(Brain other, double share)
    {
        Bidding.Approach(other.Bidding, share);
        Cards.Approach(other.Cards, share);
    }
}
