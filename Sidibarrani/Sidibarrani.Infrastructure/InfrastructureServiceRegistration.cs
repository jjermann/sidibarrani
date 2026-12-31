using Microsoft.Extensions.DependencyInjection;
using Sidibarrani.Application.Services;
using Sidibarrani.Infrastructure.Repository;

namespace Sidibarrani.Infrastructure;

public static class InfrastructureServiceRegistration
{
    public static void AddInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IStateRepository, StateRepository>();
    }
}