using System;
using System.Collections.Generic;

namespace Sidibarrani.Domain.Models;

public record GameLobby(string GameName)
{
    public Guid GameId { get; set; } = Guid.NewGuid();
    public HashSet<Guid> PlayerIdList { get; set; } = new();
    public HashSet<Guid> PlayerIdReadySet { get; set; } = new();
    public bool IsFull => PlayerIdList.Count == 4;

    public bool AreAllReady => IsFull && PlayerIdReadySet == PlayerIdList;
}