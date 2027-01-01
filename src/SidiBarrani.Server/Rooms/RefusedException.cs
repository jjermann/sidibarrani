using System;

namespace SidiBarrani.Server.Rooms;

public sealed class RefusedException(Refusal refusal) : Exception(refusal.ToString())
{
    public Refusal Refusal { get; } = refusal;
}
