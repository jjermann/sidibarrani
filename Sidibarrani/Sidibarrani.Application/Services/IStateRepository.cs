using System;
using System.Collections.Generic;
using Sidibarrani.Domain.Models;

namespace Sidibarrani.Application.Services
{
    public interface IStateRepository
    {
        State State { get; }
        Player GetPlayer(Guid playerId);
        GameLobby GetGameLobby(Guid gameId);
        IList<GameLobby> GetGameLobbyList();
    }
}
