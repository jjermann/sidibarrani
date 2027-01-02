using System.Collections.Generic;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;

namespace SidiBarrani.Rooms.Screens;

/// <summary>Where somebody sits, seen from one's own place. Play goes from Me to Right, Partner and Left.</summary>
public enum Place
{
    Me,
    Right,
    Partner,
    Left,
}

/// <summary>
/// What the app shows of a room: everything decided and seen from one's own place, so that the app only draws.
/// </summary>
public sealed record RoomScreen
{
    public required string Code { get; init; }

    /// <summary>Whether others can come; otherwise it is a table for one person and three AIs.</summary>
    public required bool IsShared { get; init; }

    /// <summary>Whether the start page shows this table to everybody.</summary>
    public required bool IsListed { get; init; }

    public required RuleSet Rules { get; init; }

    public required RulePreset Preset { get; init; }

    /// <summary>The name of whoever has chosen the rules, or null if this person did.</summary>
    public required string? RulesBy { get; init; }

    /// <summary>Another game would have other rules than the one that was played here.</summary>
    public required bool HasNewRules { get; init; }

    public required Pace Pace { get; init; }

    /// <summary>The name of whoever has switched the counting aid last, or null if this person did.</summary>
    public required string? CountAlongBy { get; init; }

    /// <summary>A game is running, also for somebody who has no seat and sees nothing of it.</summary>
    public required bool IsPlaying { get; init; }

    public required bool IsSeated { get; init; }

    public required bool IsReady { get; init; }

    /// <summary>Whether this person may change the rules and how well the AIs play.</summary>
    public required bool CanSetUp { get; init; }

    public required bool CanGetReady { get; init; }

    public required bool CanInvite { get; init; }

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

    /// <summary>No person holds the seat: an AI plays there until somebody comes.</summary>
    public required bool IsFree { get; init; }

    /// <summary>What the person is called, or the AI of a free seat.</summary>
    public required string Name { get; init; }

    public required bool IsMe { get; init; }

    public required bool IsPresent { get; init; }

    public required bool IsReady { get; init; }

    /// <summary>An AI answers for the person who holds the seat.</summary>
    public required bool HasStandIn { get; init; }

    /// <summary>The person has come during this round, which an AI plays to its end, and gets the next cards.</summary>
    public required bool IsNew { get; init; }

    public required bool IsAsked { get; init; }

    /// <summary>How well the AI of this seat plays.</summary>
    public required AiLevel Level { get; init; }

    /// <summary>What this seat said last in the present bidding.</summary>
    public required CallScreen? LastCall { get; init; }

    /// <summary>What this seat bid last in the present bidding, also if it has passed since.</summary>
    public required Bid? LastBid { get; init; }

    /// <summary>Whether this seat plays the first card, as far as the bidding has got.</summary>
    public required bool PlaysFirst { get; init; }

    public required bool CanSit { get; init; }

    /// <summary>This person had the seat in the running game and has left it: its cards are still theirs.</summary>
    public required bool IsLeftByMe { get; init; }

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

    /// <summary>What was played so far, counted; null unless the table counts along.</summary>
    public required CountScreen? Count { get; init; }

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

/// <summary>What everybody at the table could have counted, and the same for all of them.</summary>
/// <param name="CardPoints">The points of the full tricks, exact also where one writes in tens.</param>
/// <param name="TrumpsLeft">How many trumps nobody has played yet, in the own hand too; null while one bids, and without trump.</param>
/// <param name="IsMade">Whether the bid is made, or false once it no longer can be; null as long as both can happen.</param>
public sealed record CountScreen(UsAndThem CardPoints, int? TrumpsLeft, bool? IsMade);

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
