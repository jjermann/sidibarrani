using System;
using System.Threading;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Server.Rooms;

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
            rooms.MapPost("/", (OpenRoomRequest request, RoomRegistry registry) =>
                new RoomOpened(registry.Open(request.IsListed).Room.Code))
                .WithName("OpenRoom");
            rooms.MapPost("/alone", (Person me, PlayAloneRequest request, RoomRegistry registry) =>
            {
                RoomHost host = registry.Open(isListed: false);
                host.ExecuteFor(me.Id, room => room.Sit(me.Id, request.Name, new Seat(0))
                    .FillWithAi(me.Id, AiSettings.Default)
                    .GetReady(me.Id, isReady: true, room.Rules));

                return new RoomOpened(host.Room.Code);
            }).WithName("PlayAlone");

            RouteGroupBuilder room = rooms.MapGroup("/{code}")
                .WithMetadata(Refused(StatusCodes.Status404NotFound), Refused(StatusCodes.Status409Conflict));

            room.MapGet("/", (string code, Person me, RoomRegistry registry) => registry.Find(code).ScreenFor(me.Id)).WithName("GetRoom");
            room.MapGet("/stream", (string code, Person me, RoomRegistry registry, CancellationToken ct) =>
                TypedResults.ServerSentEvents(registry.Find(code).Watch(me.Id, ct))).WithName("WatchRoom");
            room.MapPut("/me", (string code, Person me, SitRequest request, RoomRegistry registry) =>
                Do(registry, code, me, current => current.Sit(me.Id, request.Name, request.Seat))).WithName("Sit");
            room.MapDelete("/me", (string code, Person me, RoomRegistry registry) =>
                Do(registry, code, me, current => current.Leave(me.Id))).WithName("Leave");
            room.MapPut("/me/ready", (string code, Person me, ReadyRequest request, RoomRegistry registry) =>
                Do(registry, code, me, current => current.GetReady(me.Id, request.IsReady, request.Rules))).WithName("GetReady");
            room.MapPost("/me/answers", (string code, Person me, AnswerRequest request, RoomRegistry registry) =>
                Do(registry, code, me, current => current.Answer(me.Id, new Answer(request.Answer), request.Moment))).WithName("Answer");
            room.MapPost("/table/clear", (string code, Person me, ClearTableRequest request, RoomRegistry registry) =>
                Do(registry, code, me, current => current.ClearTable(me.Id, request.Moment))).WithName("ClearTable");
            room.MapPut("/pace", (string code, Person me, Pace pace, RoomRegistry registry) =>
                Do(registry, code, me, current => current.ChangePace(me.Id, pace))).WithName("ChangePace");
            room.MapPut("/listing", (string code, Person me, ListingRequest request, RoomRegistry registry) =>
                Do(registry, code, me, current => current.ChangeListing(me.Id, request.IsListed))).WithName("ChangeListing");
            room.MapPut("/rules", (string code, Person me, RuleSet rules, RoomRegistry registry) =>
                Do(registry, code, me, current => current.Agree(me.Id, rules))).WithName("ChangeRules");
            room.MapPut("/seats/{seat:int:range(0,3)}/ai", (string code, int seat, Person me, AiRequest request, RoomRegistry registry) =>
                Do(registry, code, me, current => current.PutAi(me.Id, new Seat(seat), request.Level.Settings))).WithName("PutAi");
            room.MapPost("/seats/fill", (string code, Person me, RoomRegistry registry) =>
                Do(registry, code, me, current => current.FillWithAi(me.Id, AiSettings.Default))).WithName("FillWithAi");
            room.MapDelete("/seats/{seat:int:range(0,3)}", (string code, int seat, Person me, RoomRegistry registry) =>
                Do(registry, code, me, current => current.Clear(me.Id, new Seat(seat)))).WithName("ClearSeat");
            room.MapPost("/seats/{seat:int:range(0,3)}/stand-in", (string code, int seat, Person me, RoomRegistry registry) =>
                Do(registry, code, me, current => current.StandIn(me.Id, new Seat(seat)))).WithName("StandIn");
        }
    }

    private static ProducesResponseTypeMetadata Refused(int status) => new(status, typeof(CommandRefused), ["application/json"]);

    private static NoContent Do(RoomRegistry registry, string code, Person me, Func<Room, Room> command)
    {
        registry.Find(code).ExecuteFor(me.Id, command);

        return TypedResults.NoContent();
    }
}
