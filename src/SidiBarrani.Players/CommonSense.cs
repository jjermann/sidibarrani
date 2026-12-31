using System;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Players;

/// <summary>Plays open hands by simple common sense: win cheaply, give points to the partner, save the rest.</summary>
public static class CommonSense
{
    public static Card Pick(CardPlay play)
    {
        CardSet allowed = play.Allowed();

        if (allowed.Count == 1)
        {
            return allowed.First;
        }

        if (play.CardsInTrick == 0)
        {
            return Lead(play, allowed);
        }

        bool isLast = play.CardsInTrick == Seat.Count - 1;

        if (play.BestBy.Team == play.Turn.Team)
        {
            return Best(allowed, card => ((isLast ? 10 : 3) * Points(play, card)) - Strength(play, card));
        }

        CardSet winning = CardSet.Empty;

        for (CardSet rest = allowed; !rest.IsEmpty; rest = rest.Rest())
        {
            winning = play.Beats(rest.First) ? winning.With(rest.First) : winning;
        }

        return winning.IsEmpty
            ? Best(allowed, card => -(10 * Points(play, card)) - Strength(play, card))
            : Best(winning, card => isLast ? (2 * Points(play, card)) - Strength(play, card) : Strength(play, card));
    }

    // The strongest card left of a suit first, otherwise something cheap.
    private static Card Lead(CardPlay play, CardSet allowed)
    {
        CardSet others = CardSet.Empty;

        for (Seat seat = play.Turn.Next; seat != play.Turn; seat = seat.Next)
        {
            others = others.Union(play.HandOf(seat));
        }

        return Best(allowed, card => others.Common(CardValues.Stronger(play.Type, card)).IsEmpty
            ? 100 + Points(play, card)
            : -Points(play, card) - Strength(play, card));
    }

    private static int Points(CardPlay play, Card card) => CardValues.Points(play.Type, card, play.Rules.ElevenInUndenufe);

    private static int Strength(CardPlay play, Card card) => CardValues.Strength(play.Type, card);

    private static Card Best(CardSet cards, Func<Card, int> value)
    {
        Card best = cards.First;
        int highest = int.MinValue;

        for (CardSet rest = cards; !rest.IsEmpty; rest = rest.Rest())
        {
            int current = value(rest.First);
            best = current > highest ? rest.First : best;
            highest = Math.Max(highest, current);
        }

        return best;
    }
}
