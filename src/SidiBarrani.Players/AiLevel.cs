using System.Collections.Generic;
using System.Linq;

namespace SidiBarrani.Players;

/// <summary>A name for a combination of AI settings.</summary>
public enum AiLevel
{
    Beginner,
    Good,
    Strong,
}

public static class AiLevels
{
    private static readonly Dictionary<AiLevel, AiSettings> All = new()
    {
        [AiLevel.Beginner] = new AiSettings { Guesses = 0, Carelessness = 0.1 },
        [AiLevel.Good] = new AiSettings { Guesses = 0 },
        [AiLevel.Strong] = AiSettings.Default,
    };

    extension(AiLevel level)
    {
        public AiSettings Settings => All[level];
    }

    extension(AiSettings settings)
    {
        /// <summary>The level with exactly these settings, or null for a combination of one's own.</summary>
        public AiLevel? Level => All.Where(level => level.Value == settings).Select(level => (AiLevel?)level.Key).FirstOrDefault();
    }
}
