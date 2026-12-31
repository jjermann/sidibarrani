using Microsoft.Extensions.DependencyInjection;
using Sidibarrani.Application.CommandHandlers;
using Sidibarrani.Application.QueryHandlers;

namespace Sidibarrani.Application;

public static class ApplicationServiceRegistration
{
    public static void AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<LoginCommandHandler>();
        services.AddSingleton<GetGameLobbyQueryHandler>();
        services.AddSingleton<GetGameLobbyListQueryHandler>();
        services.AddSingleton<JoinGameLobbyCommandHandler>();
        services.AddSingleton<CreateGameLobbyCommandHandler>();
        services.AddSingleton<ProceedCommandHandler>();
    }
}