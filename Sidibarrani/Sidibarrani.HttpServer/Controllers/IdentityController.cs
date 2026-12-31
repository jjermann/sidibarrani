using Microsoft.AspNetCore.Mvc;
using Sidibarrani.Application.CommandHandlers;
using Sidibarrani.Domain.Models;

namespace Sidibarrani.HttpServer.Controllers;

[ApiController]
public class IdentityController : ControllerBase
{
    private readonly LoginCommandHandler _loginCommandHandler;

    public IdentityController(
        LoginCommandHandler loginCommandHandler)
    {
        _loginCommandHandler = loginCommandHandler;
    }

    [HttpPost("/login")]
    public Player Login([FromBody] string playerName)
    {
        return _loginCommandHandler.Handle(playerName);
    }
}