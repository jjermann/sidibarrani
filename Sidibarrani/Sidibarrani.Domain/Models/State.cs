using System;
using System.Collections.Generic;

namespace Sidibarrani.Domain.Models;

public class State
{
    public Dictionary<Guid, Player> PlayerDictionary { get; set; } = new();
    public Dictionary<Guid, GameLobby> GameLobbyDictionary { get; set; } = new();
}