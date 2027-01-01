using System.Collections.Generic;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Server.Rooms;

namespace SidiBarrani.Server.Screens;

/// <summary>Where somebody sits, seen from one's own place. Play goes from Me to Right, Partner and Left.</summary>
public enum Place
{
    Me,
    Right,
    Partner,
    Left,
}

public enum RulePreset
{
    House,
    Published,
    Custom,
}

public enum HolderKind
{
    Nobody,
    Person,
    Ai,
}

/// <summary>
/// What the app shows of a room: everything decided and seen from one's own place, so that the app only draws.
/// </summary>
public sealed record RoomScreen
{
    public required string Code { get; init; }

    /// <summary>Whether the lobby shows this table to everybody.</summary>
    public required bool IsListed { get; init; }

    public required RuleSet Rules { get; init; }

    public required RulePreset Preset { get; init; }

    /// <summary>The name of the other person who has changed the rules last, or null: nobody has, or this person themselves.</summary>
    public required string? RulesChangedBy { get; init; }

    public required Pace Pace { get; init; }

    /// <summary>A game is running, also for somebody who has no seat and sees nothing of it.</summary>
    public required bool IsPlaying { get; init; }

    public required bool IsSeated { get; init; }

    public required bool IsReady { get; init; }

    public required bool CanChangeRules { get; init; }

    public required bool CanGetReady { get; init; }

    public required bool HasFreeSeat { get; init; }

    /// <summary>The names of the others who still have to say that they are ready.</summary>
    public required IReadOnlyList<string> WaitingFor { get; init; }

    public required IReadOnlyList<SeatScreen> Seats { get; init; }

    /// <summary>
    /// The table, for those who were dealt cards; null for everybody else, also for somebody who takes over with the next deal.
    /// </summary>
    public required TableScreen? Table { get; init; }
}

public sealed record SeatScreen
{
    public required Seat Seat { get; init; }

    public required Place Place { get; init; }

    public required HolderKind Kind { get; init; }

    public required string? Name { get; init; }

    public required bool IsMe { get; init; }

    public required bool IsPresent { get; init; }

    public required bool IsReady { get; init; }

    /// <summary>An AI answers for the person who holds the seat.</summary>
    public required bool HasStandIn { get; init; }

    public required bool IsAsked { get; init; }

    public required AiLevel? Level { get; init; }

    /// <summary>What this seat said last in the present bidding.</summary>
    public required CallScreen? LastCall { get; init; }

    /// <summary>What this seat bid last in the present bidding, also if it has passed since.</summary>
    public required Bid? LastBid { get; init; }

    /// <summary>Whether this seat plays the first card, as far as the bidding has got.</summary>
    public required bool PlaysFirst { get; init; }

    public required bool CanSit { get; init; }

    /// <summary>This person had the seat in the running game and has left it: its cards are still theirs.</summary>
    public required bool IsLeftByMe { get; init; }

    public required bool CanPutAi { get; init; }

    public required bool CanClear { get; init; }

    public required bool CanStandIn { get; init; }
}

/// <summary>Something said in the bidding. The number counts everything said in this round: the same word again is still news.</summary>
public sealed record CallScreen(int Number, AnswerKind Kind);

/// <summary>Points of the own team and of the others, as they are written down.</summary>
public readonly record struct UsAndThem(int Us, int Them);

public sealed record TableScreen
{
    public required UsAndThem Score { get; init; }

    public required int Target { get; init; }

    public required int Moment { get; init; }

    public required Question Question { get; init; }

    public required bool IsMyTurn { get; init; }

    /// <summary>How long the question about a Sidi stays before silence counts as "nothing"; null for every other question.</summary>
    public required int? MillisecondsLeft { get; init; }

    /// <summary>The highest bid so far, later what is played; null before the first bid.</summary>
    public required ContractScreen? Contract { get; init; }

    public required IReadOnlyList<HandCard> Hand { get; init; }

    /// <summary>The cards on the table. A full trick stays there until it is put away.</summary>
    public required IReadOnlyList<TrickCard> Trick { get; init; }

    public required bool IsTrickFull { get; init; }

    /// <summary>The trick put away last, for another look; empty if there is none.</summary>
    public required IReadOnlyList<TrickCard> LastTrick { get; init; }

    /// <summary>The numbers of what may be said now, or null.</summary>
    public required int? Pass { get; init; }

    public required int? Nothing { get; init; }

    public required int? Sidi { get; init; }

    public required int? Barrani { get; init; }

    /// <summary>What could be bid now, also while others are asked; null if nothing can.</summary>
    public required BidChoice? Bids { get; init; }

    /// <summary>How the round ended, once the last trick is put away.</summary>
    public required ResultScreen? Result { get; init; }
}

/// <summary>The highest bid, who made it, and who called the Sidi or Barrani on it.</summary>
public sealed record ContractScreen(Bid Bid, Place By, Doubling Doubled, Place? DoubledBy);

/// <summary>A card of the own hand; <see cref="Answer"/> is what to send to play it, or null if it may not be played now.</summary>
public sealed record HandCard(string Card, int? Answer);

public sealed record TrickCard(string Card, Place Place, bool IsWinning);

/// <summary>Bids in steps of points, each with the answer for every game type.</summary>
public sealed record BidChoice
{
    public required IReadOnlyList<BidStep> Steps { get; init; }

    /// <summary>The suit with the most cards: only where the finger starts, not advice.</summary>
    public required GameType StartWith { get; init; }
}

public sealed record BidStep(int Points, IReadOnlyList<TypedAnswer> Types);

public sealed record TypedAnswer(GameType Type, int Answer);

public sealed record ResultScreen
{
    public required bool IsMade { get; init; }

    /// <summary>Whether the own team has won this round: made its bid, or brought down that of the others.</summary>
    public required bool IsRoundWon { get; init; }

    /// <summary>From the card points to what is written, step by step; empty if nobody bid.</summary>
    public required IReadOnlyList<ResultLine> Lines { get; init; }

    public required UsAndThem Written { get; init; }

    /// <summary>Whether the own team has won the game, or null while it goes on.</summary>
    public required bool? HasWon { get; init; }
}

public sealed record ResultLine(ScoreLineKind Kind, UsAndThem Points);
