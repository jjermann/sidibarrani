using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

[TestClass]
public sealed class PerfectPlayTests
{
    private const int TricksBefore = 6;

    [TestMethod]
    [DataRow(GameType.Spades, Undertrumping.OnlyWithNothingElse)]
    [DataRow(GameType.Spades, Undertrumping.WithoutLedSuit)]
    [DataRow(GameType.Spades, Undertrumping.Always)]
    [DataRow(GameType.Obenabe, Undertrumping.OnlyWithNothingElse)]
    [DataRow(GameType.Undenufe, Undertrumping.OnlyWithNothingElse)]
    public void PointsOfFirst_ShouldBeWhatTryingEveryCardGives(GameType type, Undertrumping undertrumping)
    {
        PerfectPlay perfect = new(tableBits: 14);
        RuleSet rules = RuleSet.House with { Undertrumping = undertrumping, ElevenInUndenufe = ElevenInUndenufe.Ace };

        for (int seed = 0; seed < 30; seed++)
        {
            // Arrange: three cards each are left, or some of a trick are already on the table
            Random random = new(seed);
            CardPlay play = new(rules, type, SomeDeal(seed).Hands, new Seat(seed % Seat.Count));

            while (play.Tricks < TricksBefore)
            {
                CardSet allowed = play.Allowed();
                play.Play(allowed.At(random.Next(allowed.Count)));
            }

            for (int i = 0; i < seed % Seat.Count; i++)
            {
                play.Play(play.Allowed().First);
            }

            // Act
            perfect.Forget();
            int points = perfect.PointsOfFirst(play);

            // Assert
            points.ShouldBe(TriedOut(play));
        }
    }

    private static int TriedOut(CardPlay play)
    {
        if (play.IsOver)
        {
            return (play.Winners & 0b1010) == 0 ? RuleSet.MatchPoints : (play.Winners & 0b0101) == 0 ? -PerfectPlay.MatchBonus
                : play.Points.First;
        }

        bool isFirst = play.Turn.Team == Team.First;
        int best = isFirst ? int.MinValue : int.MaxValue;

        for (CardSet rest = play.Allowed(); !rest.IsEmpty; rest = rest.Rest())
        {
            CardPlay next = play;
            next.Play(rest.First);
            best = isFirst ? Math.Max(best, TriedOut(next)) : Math.Min(best, TriedOut(next));
        }

        return best;
    }
}
