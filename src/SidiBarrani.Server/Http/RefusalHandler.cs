using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using SidiBarrani.Game.Rooms;

namespace SidiBarrani.Server.Http;

/// <summary>Turns a refused command into a problem response with its code; the app has the words for it.</summary>
public sealed class RefusalHandler(IProblemDetailsService problems) : IExceptionHandler
{
    private IProblemDetailsService Problems { get; } = problems;

    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not RefusedException refused)
        {
            return false;
        }

        httpContext.Response.StatusCode = refused.Refusal == Refusal.RoomNotFound ? StatusCodes.Status404NotFound : StatusCodes.Status409Conflict;

        return await Problems.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = { Extensions = new Dictionary<string, object?> { ["refusal"] = refused.Refusal.ToString() } },
        });
    }
}
