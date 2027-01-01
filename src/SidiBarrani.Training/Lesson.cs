namespace SidiBarrani.Training;

/// <summary>
/// How far off the network was in one lesson: about what calls bring, about how much better one of two calls is, and about who holds
/// what.
/// </summary>
public sealed record Lesson(double Gains, double Differences, double Holders);
