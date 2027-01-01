using SidiBarrani.Server.Rooms;

namespace SidiBarrani.Server.Http;

/// <summary>The answer to a command that was not carried out. The app has words for every reason.</summary>
public sealed record CommandRefused(Refusal Refusal);
