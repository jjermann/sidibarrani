using Microsoft.AspNetCore.Mvc;
using Sidibarrani.Application.Weather;
using Sidibarrani.Domain.Weather;

namespace Sidibarrani.HttpServer;

[ApiController]
public class WeatherForecastController : ControllerBase
{
    private readonly GetWeatherForecastQueryHandler _getWeatherForecastQueryHandler;

    public WeatherForecastController(
        GetWeatherForecastQueryHandler getWeatherForecastQueryHandler)
    {
        _getWeatherForecastQueryHandler = getWeatherForecastQueryHandler;
    }

    [HttpGet("/weatherforecast")]
    public WeatherForecast[] GetWeatherForecast()
    {
        return _getWeatherForecastQueryHandler.Handle();
    }
}