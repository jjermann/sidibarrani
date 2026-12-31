using System;
using System.Collections.Generic;
using System.Linq;
using Sidibarrani.Application.Services;
using Sidibarrani.Domain.Models;

namespace Sidibarrani.Infrastructure.Repository;

public class StateRepository : IStateRepository
{
    public State State { get; } = new();

    public Player GetPlayer(Guid playerId)
    {
        return State.PlayerDictionary[playerId];
    }

    public GameLobby GetGameLobby(Guid gameId)
    {
        return State.GameLobbyDictionary[gameId];
    }

    public IList<GameLobby> GetGameLobbyList()
    {
        return State.GameLobbyDictionary
            .Values
            .Select(g => g)
            .ToList();
    }
}