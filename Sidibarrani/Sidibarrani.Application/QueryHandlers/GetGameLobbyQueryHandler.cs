using System;
using Sidibarrani.Application.Base;
using Sidibarrani.Application.Services;
using Sidibarrani.Domain.Models;

namespace Sidibarrani.Application.QueryHandlers;

public class GetGameLobbyQueryHandler : HandlerWithInput<Guid, GameLobby>
{
    private readonly IStateRepository _stateRepository;

    public GetGameLobbyQueryHandler(
        IStateRepository stateRepository)
    {
        _stateRepository = stateRepository;
    }

    public override GameLobby Handle(Guid gameId)
    {
        return _stateRepository.GetGameLobby(gameId);
    }
}