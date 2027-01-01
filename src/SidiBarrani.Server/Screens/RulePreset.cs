using SidiBarrani.Game.Rules;

namespace SidiBarrani.Server.Screens;

/// <summary>What a whole set of rules is called.</summary>
public enum RulePreset
{
    House,
    Published,
    Custom,
}

public static class RulePresets
{
    extension(RulePreset preset)
    {
        /// <summary>The rules of that name, or null: everybody's own ones are different.</summary>
        public RuleSet? Rules => preset switch { RulePreset.House => RuleSet.House, RulePreset.Published => RuleSet.Published, _ => null };
    }

    extension(RuleSet rules)
    {
        public RulePreset Preset =>
            rules == RuleSet.House ? RulePreset.House : rules == RuleSet.Published ? RulePreset.Published : RulePreset.Custom;
    }
}
