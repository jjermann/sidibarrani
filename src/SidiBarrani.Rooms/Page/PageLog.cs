using System;
using Microsoft.Extensions.Logging;

namespace SidiBarrani.Rooms.Page;

/// <summary>A server writes into its log that a table cannot go on. Here only the page can do something about it.</summary>
public sealed class PageLog(Action<string> fail) : ILogger<RoomHost>
{
    private Action<string> Fail { get; } = fail;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => logLevel >= LogLevel.Error;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter)
    {
        if (IsEnabled(logLevel))
        {
            Fail($"{formatter(state, exception)} {exception}");
        }
    }
}
