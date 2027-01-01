namespace SidiBarrani.Training;

/// <summary>How often something is tried out at the tables instead of the best answer, and how many choices become a question.</summary>
public sealed record Curiosity(double Tries = 0, double AsksAboutCalls = 0, double AsksAboutCards = 0);
