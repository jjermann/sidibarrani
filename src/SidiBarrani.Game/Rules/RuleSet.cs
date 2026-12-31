using System.Collections.Generic;
using System.Linq;

namespace SidiBarrani.Game.Rules;

/// <summary>Every setting of the game in one place. What each means: docs/rules.md → Settings.</summary>
public sealed record RuleSet
{
    public const int MatchPoints = 257;
    public const int GeneralPoints = 500;
    public const int HighestPlainBid = 155;

    /// <summary>The way the maintainer's round plays.</summary>
    public static readonly RuleSet House = new();

    /// <summary>The rules on pagat.com, without Weisen and Stöck.</summary>
    public static readonly RuleSet Published = new()
    {
        General = General.None,
        Doubling = Doubling.Sidi,
        SidiChance = SidiChance.UntilNextSpeaks,
        FirstCard = FirstCard.HighestBidder,
        ElevenInUndenufe = ElevenInUndenufe.Ace,
        Counting = Counting.Points,
        Multiplies = Multiplies.BidOnly,
        BiddersKeepPointsWhenFailed = true,
        OthersKeepPointsAfterBarrani = true,
        BothReachTarget = BothReachTarget.HigherScore,
    };

    public int LowestBid { get; init; } = 40;

    public int BidStep { get; init; } = 10;

    public bool NoTrumpGames { get; init; } = true;

    public bool Bid157 { get; init; } = true;

    public bool MatchBonus { get; init; } = true;

    public General General { get; init; } = General.Always;

    public AfterPassing AfterPassing { get; init; } = AfterPassing.MayBidAgain;

    public NobodyBids NobodyBids { get; init; } = NobodyBids.NextSeatOpens;

    public Doubling Doubling { get; init; } = Doubling.SidiAndBarrani;

    public SidiChance SidiChance { get; init; } = SidiChance.UntilOwnPass;

    public FirstCard FirstCard { get; init; } = FirstCard.Opener;

    public Undertrumping Undertrumping { get; init; } = Undertrumping.OnlyWithNothingElse;

    public ElevenInUndenufe ElevenInUndenufe { get; init; } = ElevenInUndenufe.Six;

    public Counting Counting { get; init; } = Counting.Tens;

    public Multiplies Multiplies { get; init; } = Multiplies.WholeResult;

    public bool BiddersKeepPointsWhenFailed { get; init; }

    public bool OthersKeepPointsAfterBarrani { get; init; }

    public int Target { get; init; } = 2000;

    public BothReachTarget BothReachTarget { get; init; } = BothReachTarget.RoundWinner;

    /// <summary>The first setting that is out of range or contradicts another one, or null.</summary>
    public string? FirstProblem() =>
        LowestBid is < 40 or > 100 || LowestBid % 5 != 0 ? nameof(LowestBid)
        : BidStep is not (5 or 10) || LowestBid % BidStep != 0 ? nameof(BidStep)
        : Target is < 100 or > 10000 || Target % 10 != 0 ? nameof(Target)
        : BidStep == 5 && Counting == Counting.Tens ? nameof(BidStep)
        : !MatchBonus && General != General.None ? nameof(General)
        : !MatchBonus && Bid157 ? nameof(Bid157)
        : null;

    /// <summary>The numbers of points that can be bid, from low to high.</summary>
    public IEnumerable<int> BidPoints()
    {
        for (int points = LowestBid; points <= HighestPlainBid; points += BidStep)
        {
            yield return points;
        }

        if (Bid157 || !MatchBonus)
        {
            yield return CardValues.AllPoints;
        }

        if (MatchBonus)
        {
            yield return MatchPoints;
        }

        if (General != General.None)
        {
            yield return GeneralPoints;
        }
    }

    public bool AllowsBid(int points, GameType type) => (NoTrumpGames || type.HasTrump) && BidPoints().Contains(points);
}
