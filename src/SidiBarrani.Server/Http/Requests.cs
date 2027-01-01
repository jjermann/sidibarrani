using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;

namespace SidiBarrani.Server.Http;

public sealed record OpenRoomRequest(bool IsListed);

public sealed record RoomOpened(string Code);

public sealed record PlayAloneRequest(string Name);

public sealed record AiRequest(AiLevel Level);

public sealed record SitRequest(string Name, Seat Seat);

/// <summary>Names the rules that somebody agrees to: they may have changed a moment before.</summary>
public sealed record ReadyRequest(bool IsReady, RuleSet Rules);

public sealed record AnswerRequest(int Answer, int Moment);

public sealed record ClearTableRequest(int Moment);

public sealed record ListingRequest(bool IsListed);
