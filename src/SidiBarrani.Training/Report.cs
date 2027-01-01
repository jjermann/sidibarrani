using System;
using System.Globalization;

namespace SidiBarrani.Training;

/// <summary>
/// What a training has come to: how many rounds, questions and answers, how far off the last lessons were, and who it is now.
/// </summary>
public sealed record Report(
    TimeSpan Time,
    long Rounds,
    long AboutCalls,
    long AboutCards,
    Lesson? InBidding,
    Lesson? InCards,
    Brain Brain)
{
    /// <summary>One line for the log.</summary>
    public override string ToString() => string.Create(
        CultureInfo.InvariantCulture,
        $"{Time.TotalMinutes,5:0.0} min {Rounds,11:N0} rounds {PerSecond(AboutCalls),6:N0} + {PerSecond(AboutCards),6:N0} questions/s")
        + (InBidding is null ? "" : $"  calls {InBidding}") + (InCards is null ? "" : $"  cards {InCards}");

    private double PerSecond(long count) => count / Time.TotalSeconds;
}
