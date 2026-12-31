using System;
using Sidibarrani.Application.Base;
using Sidibarrani.Application.Services;
using Sidibarrani.Domain.Models;

namespace Sidibarrani.Application.CommandHandlers;

public class ProceedCommandHandler : HandlerWithInput<(Guid PlayerId, Guid GameId), ValidationResult>
{
    private readonly IStateRepository _stateRepository;

    public ProceedCommandHandler(
        IStateRepository stateRepository)
    {
        _stateRepository = stateRepository;
    }

    public override ValidationResult Handle((Guid PlayerId, Guid GameId) param)
    {
        try
        {
            var player = _stateRepository.GetPlayer(param.PlayerId);
            var gameLobby = _stateRepository.GetGameLobby(param.GameId);

            if (gameLobby.IsFull)
            {
                return new ValidationResult("GameLobby is full.");
            }

            gameLobby.PlayerIdReadySet.Add(player.Id);

            return new();
        }
        catch (Exception e)
        {
            return new ValidationResult(e.Message);
        }
    }
}