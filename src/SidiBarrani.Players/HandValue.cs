using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Players;

/// <summary>A rough value of a hand for a game type, only to compare hands with each other.</summary>
public static class HandValue
{
    private const int PerTrump = 8;
    private const int PerTopCard = 9;
    private const int StrengthOfKing = (int)Rank.King;

    public static int Of(GameType type, CardSet hand)
    {
        int value = 0;

        for (CardSet rest = hand; !rest.IsEmpty; rest = rest.Rest())
        {
            Card card = rest.First;
            value += type.IsTrump(card) ? PerTrump + CardValues.Points(type, card, ElevenInUndenufe.Six)
                : CardValues.Strength(type, card) > StrengthOfKing ? PerTopCard
                : !type.HasTrump && CardValues.Strength(type, card) == StrengthOfKing ? PerTopCard / 2
                : 0;
        }

        return value;
    }
}
