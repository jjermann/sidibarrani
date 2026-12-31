#pragma warning disable IDE0130, CA1008 // the choices of RuleSet, one short enum each, read best in one place
namespace SidiBarrani.Game.Rules;

public enum General
{
    None,
    WhenBid,
    Always,
}

public enum AfterPassing
{
    MayBidAgain,
    OutForThisRound,
}

public enum NobodyBids
{
    NextSeatOpens,
    SameSeatOpens,
}

public enum Doubling
{
    None,
    Sidi,
    SidiAndBarrani,
}

public enum SidiChance
{
    InTurn,
    UntilNextSpeaks,
    UntilOwnPass,
}

public enum FirstCard
{
    Opener,
    HighestBidder,
}

public enum Undertrumping
{
    OnlyWithNothingElse,
    WithoutLedSuit,
    Always,
}

public enum ElevenInUndenufe
{
    Six,
    Ace,
}

public enum Counting
{
    Tens,
    Points,
}

public enum Multiplies
{
    WholeResult,
    BidOnly,
}

public enum BothReachTarget
{
    RoundWinner,
    HigherScore,
}
