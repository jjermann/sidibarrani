using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Server.Http;
using SidiBarrani.Server.Rooms;
using SidiBarrani.Server.Screens;

namespace SidiBarrani.Offline;

/// <summary>
/// The server inside the page, for one person without internet: the same commands reach the same rooms, and the same screens come back.
/// </summary>
public sealed class PageServer(TimeProvider time, ILogger<RoomHost> logger)
{
    private const int Ok = 200;
    private const int Done = 204;
    private const int BadRequest = 400;
    private const int NotFound = 404;
    private const int Conflict = 409;

    // The same times as in the appsettings.json of the server. Nobody can lose the connection to their own page.
    private static readonly RoomOptions Times = new()
    {
        AiPause = TimeSpan.FromSeconds(1.6),
        TrickPause = TimeSpan.FromSeconds(2.5),
        SidiPause = TimeSpan.FromSeconds(5),
        Patience = TimeSpan.FromDays(1),
        AwayAfter = TimeSpan.FromDays(1),
        EmptyRoomLife = TimeSpan.FromDays(1),
    };

    private static readonly Guid Me = Guid.Parse("00000000-0000-0000-0000-000000000001");

    // A setting that is not known any more must not be skipped: the game would go on by other rules, and nobody would notice.
    private static readonly JsonSerializerOptions Strict =
        new(ApiJson.Options) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow };

    private RoomRegistry Rooms { get; } = new(Options.Create(Times), time, logger);

    /// <summary>Carries out a command. Returns its status and what the server would send.</summary>
    public (int Status, string Body) Send(string method, string path, string body)
    {
        try
        {
            object? answer = Answer(method, path.Split('/', StringSplitOptions.RemoveEmptyEntries)[1..], body);

            return answer is null ? (Done, "") : (Ok, JsonSerializer.Serialize(answer, ApiJson.Options));
        }
        catch (RefusedException refused)
        {
            string reason = JsonSerializer.Serialize(new CommandRefused(refused.Refusal), ApiJson.Options);

            return (refused.Refusal == Refusal.RoomNotFound ? NotFound : Conflict, reason);
        }
        catch (JsonException)
        {
            return (BadRequest, "{}");
        }
    }

    public bool Has(string code) => Send("GET", $"/api/rooms/{code}", "").Status == Ok;

    /// <summary>The screens of a table, from now on, and after each of them the table to keep; null once its person has left it.</summary>
    public async IAsyncEnumerable<(string Screen, string? Room)> Watch(
        string code,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        RoomHost host = Rooms.Find(code);

        await foreach (RoomScreen screen in host.Watch(Me, ct))
        {
            KeptRoom? kept = KeptRoom.Of(host.Room, Me);

            yield return (
                JsonSerializer.Serialize(screen, ApiJson.Options),
                kept is null ? null : JsonSerializer.Serialize(kept, ApiJson.Options));
        }
    }

    /// <summary>
    /// Puts a table back that was kept when the page was closed, or throws: then there is no table, not even an empty one.
    /// </summary>
    public void Restore(string kept)
    {
        bool isOfTheFirstVersion = JsonNode.Parse(kept)?["ais"] is not null;
        KeptRoom table = (isOfTheFirstVersion
                ? JsonSerializer.Deserialize<FirstKeptRoom>(kept, Strict)?.Today
                : JsonSerializer.Deserialize<KeptRoom>(kept, Strict))
            ?? throw new JsonException("No table was kept.");
        Room room = table.Restore(Me);
        Rooms.Open(Me, name: "", isShared: false, room.Code).ExecuteFor(Me, _ => room);
    }

    // The addresses of RoomEndpoints. Only what is a stream there is Watch here, and there is no list of tables.
    private object? Answer(string method, string[] path, string body) =>
        (method, path) switch
        {
            ("GET", ["rules"]) => RuleCatalog.Screen,
            ("POST", ["rules", "check"]) => Read<RulesChange>(body).Check(),
            ("POST", ["rooms"]) => Read<OpenRoomRequest>(body).OpenIn(Rooms, Me),
            ("GET", ["rooms", string code]) => Rooms.Find(code).ScreenFor(Me),
            (_, ["rooms", string code, .. string[] rest]) => Do(code, CommandOf(method, rest, body)),
            _ => throw new RefusedException(Refusal.RoomNotFound),
        };

    // All of them, also those among several people: the room refuses them by itself, and nobody has to keep a list of which these are.
    private static Func<Room, Room> CommandOf(string method, string[] path, string body) =>
        (method, path) switch
        {
            ("PUT", ["me"]) => With<SitRequest>(body, (room, sit) => room.Sit(Me, sit.Name, sit.Seat)),
            ("DELETE", ["me"]) => room => room.Leave(Me),
            ("PUT", ["me", "ready"]) => With<ReadyRequest>(body, (room, ready) => room.GetReady(Me, ready.IsReady, ready.Rules)),
            ("POST", ["me", "answers"]) =>
                With<AnswerRequest>(body, (room, answer) => room.Answer(Me, new Answer(answer.Answer), answer.Moment)),
            ("POST", ["table", "clear"]) => With<ClearTableRequest>(body, (room, clear) => room.ClearTable(Me, clear.Moment)),
            ("PUT", ["pace"]) => With<Pace>(body, (room, pace) => room.ChangePace(Me, pace)),
            ("PUT", ["listing"]) => With<ListingRequest>(body, (room, listing) => room.ChangeListing(Me, listing.IsListed)),
            ("PUT", ["rules"]) => With<RuleSet>(body, (room, rules) => room.Agree(Me, rules)),
            ("PUT", ["levels"]) => With<LevelsRequest>(body, (room, levels) => room.ChangeLevels(Me, levels.Levels)),
            ("DELETE", ["seats", string seat]) => room => room.Clear(Me, SeatOf(seat)),
            ("POST", ["seats", string seat, "stand-in"]) => room => room.StandIn(Me, SeatOf(seat)),
            _ => throw new RefusedException(Refusal.RoomNotFound),
        };

    private static Func<Room, Room> With<T>(string body, Func<Room, T, Room> command)
    {
        T request = Read<T>(body);

        return room => command(room, request);
    }

    private static Seat SeatOf(string number) => Seat.All.Single(seat => seat.ToString() == number);

    private static T Read<T>(string body) => JsonSerializer.Deserialize<T>(body, ApiJson.Options)!;

    private object? Do(string code, Func<Room, Room> command)
    {
        Rooms.Find(code).ExecuteFor(Me, command);

        return null;
    }
}
