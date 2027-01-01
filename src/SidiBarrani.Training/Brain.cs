namespace SidiBarrani.Training;

/// <summary>Somebody at the practice tables, who answers thousands of questions at once.</summary>
public interface IBrain
{
    /// <inheritdoc cref="LearningNetwork.Values"/>
    float[] ValuesOfCalls(SightBuffer sights);

    /// <inheritdoc cref="LearningNetwork.BestCards"/>
    byte[] BestCards(SightBuffer sights, long[] allowed);
}

/// <summary>Everything somebody has learned: one network for the bidding, one for the cards.</summary>
public sealed record Brain(LearningNetwork Bidding, LearningNetwork Cards) : IBrain
{
    public float[] ValuesOfCalls(SightBuffer sights) => Bidding.Values(sights);

    public byte[] BestCards(SightBuffer sights, long[] allowed) => Cards.BestCards(sights, allowed);

    /// <summary>The same once more, to play while this one learns.</summary>
    public Brain Copy() => new(Bidding.Copy(), Cards.Copy());

    /// <summary>Takes over what another one has learned.</summary>
    public void Follow(Brain other)
    {
        Bidding.Follow(other.Bidding);
        Cards.Follow(other.Cards);
    }
}
