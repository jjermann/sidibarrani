using System;

namespace SidiBarrani.Game.Rooms;

public sealed class RefusedException(Refusal refusal) : Exception(refusal.ToString())
{
    public Refusal Refusal { get; } = refusal;
}
