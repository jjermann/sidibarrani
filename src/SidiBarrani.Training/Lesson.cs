using System.Globalization;

namespace SidiBarrani.Training;

/// <summary>
/// How far off the network was in one lesson: about what the round brings on the whole, about how much better one answer is than the
/// others, and about who holds what.
/// </summary>
public sealed record Lesson(double Whole, double Differences, double Holders)
{
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Whole:0.000} {Differences:0.000} {Holders:0.000}");
}
