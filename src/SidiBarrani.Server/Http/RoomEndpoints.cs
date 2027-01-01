using System.Threading;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SidiBarrani.Rooms;
using SidiBarrani.Rooms.Api;

namespace SidiBarrani.Server.Http;

/// <summary>
/// Commands in, views out. A command returns nothing: what it changed arrives with the next view, for everybody alike.
/// </summary>
public static class RoomEndpoints
{
    extension(IEndpointRouteBuilder app)
    {
        public void MapRooms()
        {
            RouteGroupBuilder rooms = app.MapGroup("/api/rooms").WithTags("Rooms");

            rooms.MapGet("/", (RoomRegistry registry) => registry.List()).WithName("ListRooms");
            rooms.MapGet("/stream", (RoomRegistry registry, CancellationToken ct) => TypedResults.ServerSentEvents(registry.WatchList(ct)))
                .WithName("WatchRooms");
            rooms.MapPost("/", (Person me, OpenRoomRequest request, RoomRegistry registry) => request.OpenIn(registry, me.Id))
                .WithName("OpenRoom").WithMetadata(Refused(StatusCodes.Status409Conflict));

            RouteGroupBuilder room = rooms.MapGroup("/{code}")
                .WithMetadata(Refused(StatusCodes.Status404NotFound), Refused(StatusCodes.Status409Conflict));

            room.MapGet("/", (string code, Person me, RoomRegistry registry) => registry.Find(code).ScreenFor(me.Id)).WithName("GetRoom");
            room.MapGet("/stream", (string code, Person me, RoomRegistry registry, CancellationToken ct) =>
                TypedResults.ServerSentEvents(registry.Find(code).Watch(me.Id, ct))).WithName("WatchRoom");
            room.MapPost("/commands", (string code, Person me, RoomCommand command, RoomRegistry registry) =>
            {
                registry.Find(code).ExecuteFor(me.Id, current => current.Do(me.Id, command));

                return TypedResults.NoContent();
            }).WithName("DoInRoom");
        }
    }

    public static ProducesResponseTypeMetadata Refused(int status) => new(status, typeof(CommandRefused), ["application/json"]);
}
