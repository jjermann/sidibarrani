#pragma warning disable IDE0130 // the bodies of the commands, a few lines each, read best in one place
using SidiBarrani.Game.Rooms;
using SidiBarrani.Game.Rounds;

namespace SidiBarrani.Server.Http;

public sealed record OpenRoomRequest(bool IsListed);

public sealed record RoomOpened(string Code);

public sealed record PlayAloneRequest(string Name);

public sealed record AiRequest(AiLevel Level);

public sealed record SitRequest(string Name, Seat Seat);

public sealed record ReadyRequest(bool IsReady);

public sealed record AnswerRequest(int Answer, int Moment);

public sealed record ClearTableRequest(int Moment);
