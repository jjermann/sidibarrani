using System.Collections.Generic;
using Sidibarrani.Application.Base;
using Sidibarrani.Application.Services;
using Sidibarrani.Domain.Models;

namespace Sidibarrani.Application.QueryHandlers;

public class GetGameLobbyListQueryHandler : HandlerWithoutInput<IList<GameLobby>>
{
    private readonly IStateRepository _stateRepository;

    public GetGameLobbyListQueryHandler(
        IStateRepository stateRepository)
    {
        _stateRepository = stateRepository;
    }

    public override IList<GameLobby> Handle()
    {
        return _stateRepository.GetGameLobbyList();
    }
}