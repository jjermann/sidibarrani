using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Sidibarrani.Application.CommandHandlers;
using Sidibarrani.Application.QueryHandlers;
using Sidibarrani.Domain.Models;

namespace Sidibarrani.HttpServer.Controllers;

[ApiController]
public class GameLobbyController : ControllerBase
{
    private readonly GetGameLobbyListQueryHandler _getGameLobbyListQueryHandler;
    private readonly GetGameLobbyQueryHandler _getGameLobbyQueryHandler;
    private readonly JoinGameLobbyCommandHandler _joinGameLobbyCommandHandler;
    private readonly CreateGameLobbyCommandHandler _createGameLobbyCommandHandler;
    private readonly ProceedCommandHandler _proceedCommandHandler;

    public GameLobbyController(
        GetGameLobbyListQueryHandler getGameLobbyListQueryHandler,
        GetGameLobbyQueryHandler getGameLobbyQueryHandler,
        JoinGameLobbyCommandHandler joinGameLobbyCommandHandler,
        CreateGameLobbyCommandHandler createGameLobbyCommandHandler,
        ProceedCommandHandler proceedCommandHandler)
    {
        _getGameLobbyListQueryHandler = getGameLobbyListQueryHandler;
        _getGameLobbyQueryHandler = getGameLobbyQueryHandler;
        _joinGameLobbyCommandHandler = joinGameLobbyCommandHandler;
        _createGameLobbyCommandHandler = createGameLobbyCommandHandler;
        _proceedCommandHandler = proceedCommandHandler;
    }

    [HttpGet("/gamelobby")]
    public IList<GameLobby> GetGameLobbyList()
    {
        return _getGameLobbyListQueryHandler.Handle();
    }

    [HttpGet("/gamelobby/{gameId}")]
    public GameLobby GetGameLobby([FromRoute] Guid gameId)
    {
        return _getGameLobbyQueryHandler.Handle(gameId);
    }

    [HttpPost("/gamelobby/{gameId}/join")]
    public ValidationResult JoinGameLobby([FromRoute] Guid gameId, [FromBody] Guid playerId)
    {
        return _joinGameLobbyCommandHandler.Handle((playerId, gameId));
    }

    [HttpPost("/gamelobby/create")]
    public Guid CreateGameLobby([FromBody] string gameName)
    {
        return _createGameLobbyCommandHandler.Handle(gameName);
    }

    [HttpPost("/gamelobby/{gameId}/proceed")]
    public ValidationResult Proceed([FromRoute] Guid gameId, [FromBody] Guid playerId)
    {
        return _proceedCommandHandler.Handle((playerId, gameId));
    }
}