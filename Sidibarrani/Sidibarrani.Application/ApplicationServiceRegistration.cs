using Microsoft.Extensions.DependencyInjection;
using Sidibarrani.Application.Weather;

namespace Sidibarrani.Application;

public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<GetWeatherForecastQueryHandler>();

        return services;
    }
}