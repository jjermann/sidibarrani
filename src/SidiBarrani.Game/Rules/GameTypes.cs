using System;
using System.Collections.Generic;
using SidiBarrani.Game.Cards;

namespace SidiBarrani.Game.Rules;

public static class GameTypes
{
    public const int Count = 6;

    public static readonly IReadOnlyList<GameType> All = Enum.GetValues<GameType>();

    extension(GameType type)
    {
        public bool HasTrump => type < GameType.Obenabe;

        public bool IsTrump(Card card) => type.HasTrump && card.Suit == (Suit)type;
    }
}
