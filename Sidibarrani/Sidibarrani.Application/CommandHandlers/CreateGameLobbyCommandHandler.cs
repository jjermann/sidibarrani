using System;
using Sidibarrani.Application.Base;
using Sidibarrani.Application.Services;
using Sidibarrani.Domain.Models;

namespace Sidibarrani.Application.CommandHandlers;

public class CreateGameLobbyCommandHandler: HandlerWithInput<string, Guid>
{
    private readonly IStateRepository _stateRepository;

    public CreateGameLobbyCommandHandler(
        IStateRepository stateRepository)
    {
        _stateRepository = stateRepository;
    }

    public override Guid Handle(string gameName)
    {
        var gameLobby = new GameLobby(gameName);
        _stateRepository.State.GameLobbyDictionary[gameLobby.GameId] = gameLobby;

        return gameLobby.GameId;
    }
}