using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using SidiBarrani.Rooms;
using SidiBarrani.Rooms.Api;

namespace SidiBarrani.Server.Http;

/// <summary>Turns a refused command into an answer with its reason.</summary>
public sealed class RefusalHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not RefusedException refused)
        {
            return false;
        }

        httpContext.Response.StatusCode =
            refused.Refusal == Refusal.RoomNotFound ? StatusCodes.Status404NotFound : StatusCodes.Status409Conflict;
        await httpContext.Response.WriteAsJsonAsync(new CommandRefused(refused.Refusal), cancellationToken);

        return true;
    }
}
