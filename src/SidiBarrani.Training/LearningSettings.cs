namespace SidiBarrani.Training;

/// <summary>What a learner learns, and how.</summary>
public sealed record LearningSettings
{
    public bool LearnsBidding { get; init; } = true;

    public bool LearnsCards { get; init; } = true;

    public int Tables { get; init; } = 4096;

    /// <summary>How many of its choices at the tables it asks about.</summary>
    public double AsksAboutCalls { get; init; } = 0.3;

    public double AsksAboutCards { get; init; } = 0.1;

    public int PerLesson { get; init; } = 120_000;

    public int Kept { get; init; } = 1_000_000;

    /// <summary>How often it looks at each memory.</summary>
    public double Repeats { get; init; } = 3;

    /// <summary>How large its steps are for one who begins from nothing. Whoever goes on from something needs only a quarter.</summary>
    public double Rate { get; init; } = 2e-3;

    public double TriesAtFirst { get; init; } = 0.5;
}
