using System;
using Sidibarrani.Application.Base;
using Sidibarrani.Application.Services;
using Sidibarrani.Domain.Models;

namespace Sidibarrani.Application.CommandHandlers;

public class LoginCommandHandler : HandlerWithInput<string, Player>
{
    private readonly IStateRepository _stateRepository;

    public LoginCommandHandler(
        IStateRepository stateRepository)
    {
        _stateRepository = stateRepository;
    }

    public override Player Handle(string param)
    {
        var player = new Player(Guid.NewGuid(), param);
        _stateRepository.State.PlayerDictionary[player.Id] = player;

        return player;
    }
}