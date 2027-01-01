using System;
using System.Threading;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Routing;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Server.Rooms;
using SidiBarrani.Server.Screens;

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
            rooms.MapPost("/", (Person me, OpenRoomRequest request, RoomRegistry registry) =>
            {
                // Tried on a table that nobody sees: what is refused must not leave one behind.
                WithChoice(Room.Open("", me.Id, request.Name, request.IsShared, isListed: false), me.Id, request);
                RoomHost host = registry.Open(me.Id, request.Name, request.IsShared);
                host.ExecuteFor(me.Id, room => WithChoice(room, me.Id, request));

                return new RoomOpened(host.Room.Code);
            }).WithName("OpenRoom").WithMetadata(Refused(StatusCodes.Status409Conflict));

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
            room.MapPut("/levels", (string code, Person me, LevelsRequest request, RoomRegistry registry) =>
                Do(registry, code, me, current => current.ChangeLevels(me.Id, request.Levels))).WithName("ChangeLevels");
            room.MapDelete("/seats/{seat:int:range(0,3)}", (string code, int seat, Person me, RoomRegistry registry) =>
                Do(registry, code, me, current => current.Clear(me.Id, new Seat(seat)))).WithName("ClearSeat");
            room.MapPost("/seats/{seat:int:range(0,3)}/stand-in", (string code, int seat, Person me, RoomRegistry registry) =>
                Do(registry, code, me, current => current.StandIn(me.Id, new Seat(seat)))).WithName("StandIn");
        }
    }

    private static ProducesResponseTypeMetadata Refused(int status) => new(status, typeof(CommandRefused), ["application/json"]);

    private static Room WithChoice(Room room, Guid me, OpenRoomRequest request)
    {
        Room chosen = room.Agree(me, request.Preset.Rules ?? request.Rules ?? throw new RefusedException(Refusal.SettingNotPossible))
            .ChangeLevels(me, request.Levels)
            .ChangePace(me, request.Pace ?? room.Pace);

        return chosen.GetReady(me, request.IsReady, chosen.Rules);
    }

    private static NoContent Do(RoomRegistry registry, string code, Person me, Func<Room, Room> command)
    {
        registry.Find(code).ExecuteFor(me.Id, command);

        return TypedResults.NoContent();
    }
}
