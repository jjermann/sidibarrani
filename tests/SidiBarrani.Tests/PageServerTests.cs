using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Rooms;
using SidiBarrani.Rooms.Api;
using SidiBarrani.Rooms.Page;
using SidiBarrani.Rooms.Screens;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>The server inside the page. The app must not notice which of the two it talks to.</summary>
[TestClass]
public sealed class PageServerTests
{
    private const string Command = "POST /api/rooms/{code}/commands";

    /// <summary>
    /// No commands: what is a stream there is <see cref="PageServer.Watch"/>, the list is for friends, and the decks are files.
    /// </summary>
    private static readonly string[] OtherwiseInThePage =
    [
        "GET /api/rooms",
        "GET /api/rooms/stream",
        "GET /api/rooms/{code}/stream",
        "GET /api/decks",
    ];

    /// <summary>A table for one person, before the game.</summary>
    private static readonly OpenRoomRequest TableAlone = new(
        Name: "",
        IsShared: false,
        IsReady: false,
        RulePreset.House,
        Rules: null,
        Levels: [AiLevel.Strong, AiLevel.Good, AiLevel.Good, AiLevel.Beginner],
        new Pace { Speed = Speed.Slow });

    /// <summary>Everything the app can want from a table.</summary>
    private static readonly (string Request, object? Body)[] Commands =
    [
        ("GET /api/rooms/{code}", null),
        (Command, new { @do = "Sit", name = "Anna", seat = 1 }),
        (Command, new { @do = "ChangePace", pace = new { speed = "Fast", clearByHand = false } }),
        (Command, new { @do = "ChangeListing", isListed = true }),
        (Command, new { @do = "ChangeRules", rules = RuleSet.House with { BidStep = 5 } }),
        (Command, new { @do = "ChangeRules", rules = RuleSet.Published }),
        (Command, new { @do = "ChangeLevels", levels = new[] { "Strong", "Beginner", "Good", "Strong" } }),
        (Command, new { @do = "ChangeLevels", levels = new[] { "Strong" } }),
        (Command, new { @do = "ChangeLevels", levels = new[] { "Genius" } }),
        (Command, new { @do = "ClearSeat", seat = 2 }),
        (Command, new { @do = "StandIn", seat = 2 }),
        (Command, new { @do = "GiveAnswer", answer = 36, moment = 99 }),
        (Command, new { @do = "ClearTable", moment = 99 }),
        (Command, new { @do = "GetReady", isReady = true, rules = RuleSet.House }),
        (Command, new { @do = "GetReady", isReady = false, rules = RuleSet.Published }),
    ];

    /// <summary>One person uses all of it: before a game, during one, and after having left.</summary>
    private static readonly (string Request, object? Body)[] Visit =
    [
        ("GET /api/rules", null),
        ("POST /api/rules/check", new { before = RuleSet.House, after = RuleSet.House with { MatchBonus = false } }),
        ("POST /api/rules/check", new { before = RuleSet.House, after = new RuleSet { Target = 17 } }),
        ("POST /api/rules/check", new { before = RuleSet.House }),
        ("POST /api/rooms", new { name = "", isShared = false, isReady = true, preset = "Custom", rules = new { doubling = "Thrice" } }),
        ("POST /api/rooms", TableAlone with { Preset = RulePreset.Custom }),
        ("POST /api/rooms", TableAlone with { Preset = RulePreset.Custom, Rules = new RuleSet { Target = 17 } }),
        ("POST /api/rooms", TableAlone with { Preset = RulePreset.Custom, Rules = new RuleSet { Target = 500 } }),
        .. Commands,
        (Command, new { @do = "GetReady", isReady = true, rules = RuleSet.Published }),
        .. Commands,
        (Command, new { @do = "Leave" }),
        .. Commands,
        ("POST /api/rooms", TableAlone with { IsReady = true }),
        .. Commands,
    ];

    /// <summary>
    /// The second round of a game, by rules of one's own, with a full trick on the table: as the first two published versions kept it, both of
    /// 1 January 2027. Phones bring such a text along after an update, so what is written here stays as it is, and a version that is
    /// published and keeps a table in another way needs another example.
    /// </summary>
    private const string KeptByTheFirstVersion = """
        {
          "code": "K7WMQ3", "name": "Anna", "seat": 0,
          "rules": {
            "lowestBid": 40, "bidStep": 10, "noTrumpGames": true, "bid157": true, "matchBonus": true, "general": "None",
            "afterPassing": "MayBidAgain", "nobodyBids": "NextSeatOpens", "doubling": "Sidi", "sidiChance": "UntilNextSpeaks",
            "firstCard": "HighestBidder", "undertrumping": "OnlyWithNothingElse", "elevenInUndenufe": "Ace", "counting": "Points",
            "multiplies": "BidOnly", "biddersKeepPointsWhenFailed": true, "othersKeepPointsAfterBarrani": true, "target": 1500,
            "bothReachTarget": "HigherScore"
          },
          "pace": { "speed": "Fast", "clearByHand": true },
          "ais": [
            null,
            { "settings": { "guesses": 0, "carelessness": 0.1 }, "name": "Sepp" },
            { "settings": { "guesses": 320, "carelessness": 0 }, "name": "R\u00F6sli" },
            { "settings": { "guesses": 0, "carelessness": 0 }, "name": "Annegret" }
          ],
          "rounds": [
            {
              "hands": [19377725586, 12899582537, 35165586724, 1276581888], "opener": 0,
              "steps": [
                [0,72],[3,37],[1,36],[2,36],[3,36],[0,1],[1,0],[2,2],[3,11],[2,5],[3,12],[0,4],[1,3],[2,8],[3,16],[0,7],[1,6],[2,10],[3,17],
                [0,13],[1,9],[3,18],[0,24],[1,21],[2,19],[0,15],[1,22],[2,14],[3,20],[0,25],[1,23],[2,28],[3,26],[3,27],[0,31],[1,32],[2,29],
                [1,33],[2,35],[3,30],[0,34]
              ]
            },
            {
              "hands": [39733708866, 469799812, 26309624833, 2206343224], "opener": 1,
              "steps": [[1,196],[0,37],[2,36],[3,36],[0,36],[1,2],[2,0],[3,3],[0,1],[3,4],[0,6],[1,7],[2,10]]
            }
          ],
          "isTrickCleared": false, "isReady": false
        }
        """;

    private const string KeptByTheSecondVersion = """
        {
          "code": "K7WMQ3",
          "rules": {
            "lowestBid": 40, "bidStep": 10, "noTrumpGames": true, "bid157": true, "matchBonus": true, "general": "None",
            "afterPassing": "MayBidAgain", "nobodyBids": "NextSeatOpens", "doubling": "Sidi", "sidiChance": "UntilNextSpeaks",
            "firstCard": "HighestBidder", "undertrumping": "OnlyWithNothingElse", "elevenInUndenufe": "Ace", "counting": "Points",
            "multiplies": "BidOnly", "biddersKeepPointsWhenFailed": true, "othersKeepPointsAfterBarrani": true, "target": 1500,
            "bothReachTarget": "HigherScore"
          },
          "levels": ["Strong", "Beginner", "Strong", "Good"],
          "pace": { "speed": "Fast", "clearByHand": true },
          "rounds": [
            {
              "hands": [19377725586, 12899582537, 35165586724, 1276581888], "opener": 0,
              "steps": [
                [0,72],[3,37],[1,36],[2,36],[3,36],[0,1],[1,0],[2,2],[3,11],[2,5],[3,12],[0,4],[1,3],[2,8],[3,16],[0,7],[1,6],[2,10],[3,17],
                [0,13],[1,9],[3,18],[0,24],[1,21],[2,19],[0,15],[1,22],[2,14],[3,20],[0,25],[1,23],[2,28],[3,26],[3,27],[0,31],[1,32],[2,29],
                [1,33],[2,35],[3,30],[0,34]
              ]
            },
            {
              "hands": [39733708866, 469799812, 26309624833, 2206343224], "opener": 1,
              "steps": [[1,196],[0,37],[2,36],[3,36],[0,36],[1,2],[2,0],[3,3],[0,1],[3,4],[0,6],[1,7],[2,10]]
            }
          ],
          "isTrickCleared": false
        }
        """;

    private static readonly WebApplicationFactory<Program> Factory = new();

    [ClassCleanup]
    public static void StopServer() => Factory.Dispose();

    [TestMethod]
    public async Task Page_ForEveryCommandOfTheApp_ShouldAnswerLikeTheServer()
    {
        // Arrange
        using HttpClient server = Factory.CreateClient();
        PageServer page = new(new FakeTimeProvider(), NullLogger<RoomHost>.Instance);

        // Act
        string[] fromServer = await Visited(async (method, path, body) =>
        {
            using HttpRequestMessage request = new(new HttpMethod(method), path)
            { Content = body == "" ? null : new StringContent(body, Encoding.UTF8, "application/json") };
            using HttpResponseMessage response = await server.SendAsync(request);

            return ((int)response.StatusCode, await response.Content.ReadAsStringAsync());
        });
        string[] fromPage = await Visited((method, path, body) => Task.FromResult(page.Send(method, path, body)));

        // Assert
        fromPage.ShouldBe(fromServer);
    }

    [TestMethod]
    public async Task Visit_ShouldUseEverythingTheServerOffers()
    {
        // Arrange
        using HttpClient server = Factory.CreateClient();

        // Act
        JsonNode description = (await server.GetFromJsonAsync<JsonNode>("/openapi/v1.json"))!;
        JsonObject commands = description["components"]!["schemas"]![nameof(RoomCommand)]!["discriminator"]!["mapping"]!.AsObject();
        string[] offered =
        [
            .. from path in description["paths"]!.AsObject()
               from method in path.Value!.AsObject()
               let request = $"{method.Key.ToUpperInvariant()} {path.Key}"
               from wish in request == Command ? commands.Select(command => $"{request} {command.Key}") : [request]
               select wish,
        ];

        // Assert
        offered.Except(OtherwiseInThePage)
            .ShouldBe(Visit.Select(WishOf).Distinct(), ignoreOrder: true, "or the page could lack it, and nobody would notice");
    }

    [TestMethod]
    [DataRow("""{ "do": "Fly" }""", "there is no such command")]
    [DataRow("null", "it is none at all")]
    [DataRow("""{ "seat": 1 }""", "it does not say what to do")]
    public void Page_WhenACommandIsNotOne_ShouldRefuseItLikeTheServer(string body, string why)
    {
        // Arrange
        PageServer page = new(new FakeTimeProvider(), NullLogger<RoomHost>.Instance);

        // Act
        (int status, _) = page.Send("POST", "/api/rooms/NOROOM/commands", body);

        // Assert
        status.ShouldBe((int)HttpStatusCode.BadRequest, why);
    }

    [TestMethod]
    [Timeout(60_000)]
    public async Task Page_WhenPlayingAlone_ShouldLeadThroughARoundAndKeepItUntilItIsLeft()
    {
        // Arrange: the time flies, and the AIs do not think
        FakeTimeProvider time = new();
        using Timer clock = new(_ => time.Advance(TimeSpan.FromSeconds(1)), null, dueTime: 0, period: 5);
        PageServer page = new(time, NullLogger<RoomHost>.Instance);
        OpenRoomRequest withoutThinking = TableAlone with { IsReady = true, Levels = [AiLevel.Good, AiLevel.Good, AiLevel.Good, AiLevel.Good] };
        string opened = page.Send("POST", "/api/rooms", JsonSerializer.Serialize(withoutThinking, ApiJson.Options)).Body;
        string code = JsonNode.Parse(opened)!["code"]!.GetValue<string>();
        string room = $"/api/rooms/{code}";
        string commands = $"{room}/commands";
        await using IAsyncEnumerator<(string Screen, string? Room)> screens =
            page.Watch(code, CancellationToken.None).GetAsyncEnumerator();

        // Act
        while (await screens.MoveNextAsync() && JsonNode.Parse(screens.Current.Screen)!["table"]! is { } table && table["result"] is null)
        {
            if ((bool)table["isTrickFull"]!)
            {
                page.Send("POST", commands, $$"""{ "do": "ClearTable", "moment": {{table["moment"]}} }""").Status.ShouldBe(204);
            }
            else if ((bool)table["isMyTurn"]!)
            {
                JsonNode? answer = table["pass"] ?? table["nothing"]
                    ?? table["hand"]!.AsArray().Select(card => card!["answer"]).First(number => number is not null);
                page.Send("POST", commands, $$"""{ "do": "GiveAnswer", "answer": {{answer}}, "moment": {{table["moment"]}} }""");
            }
        }

        PageServer nextVisit = new(new FakeTimeProvider(), NullLogger<RoomHost>.Instance);
        nextVisit.Restore(screens.Current.Room!);
        string result = screens.Current.Screen;
        page.Send("POST", commands, """{ "do": "Leave" }""").Status.ShouldBe(204);
        await screens.MoveNextAsync();

        // Assert
        nextVisit.Send("GET", room, "").ShouldBe((200, result));
        screens.Current.Room.ShouldBeNull("there is nothing to come back to");
    }

    [TestMethod]
    public void Restore_OfATextThatCannotBePlayedAgain_ShouldBeRefusedAndLeaveNoTable()
    {
        // Arrange
        KeptRoom room = KeptRoom.Of(Examples.Alone().Ready(Me).Deal(SomeDeal(), Anna).AfterBidding().AfterCards(5), Me)!;
        KeptRound round = room.Rounds[0];
        string text = JsonSerializer.Serialize(room, ApiJson.Options);
        KeptRoom otherRules = room with { Rules = RuleSet.House with { LowestBid = 100 } };
        KeptRoom cardTwice = room with { Rounds = [round with { Hands = [.. round.Hands.Take(3), round.Hands[0]] }] };
        KeptRoom notAllowed = room with { Rounds = [round with { Steps = [.. round.Steps, round.Steps[^1]] }] };
        (string Why, string Kept)[] spoiled =
        [
            ("nothing", ""),
            ("no table", "null"),
            ("something else", "{}"),
            ("cut off", text[..^20]),
            ("a value nobody knows", text.Replace("\"Tens\"", "\"Dozens\"", StringComparison.Ordinal)),
            ("a setting nobody knows", text.Replace("\"counting\"", "\"writing\"", StringComparison.Ordinal)),
            ("a bid that is too low by other rules", JsonSerializer.Serialize(otherRules, ApiJson.Options)),
            ("a hand that was dealt twice", JsonSerializer.Serialize(cardTwice, ApiJson.Options)),
            ("a card that was played twice", JsonSerializer.Serialize(notAllowed, ApiJson.Options)),
        ];

        foreach ((string why, string kept) in spoiled)
        {
            PageServer page = new(new FakeTimeProvider(), NullLogger<RoomHost>.Instance);

            // Act, Assert
            Should.Throw<Exception>(() => page.Restore(kept), why);
            page.Has(room.Code).ShouldBeFalse($"{why}: an empty table would take the place of the kept one");
        }
    }

    [TestMethod]
    [DataRow(KeptByTheFirstVersion, DisplayName = "The first version")]
    [DataRow(KeptByTheSecondVersion, DisplayName = "The second version")]
    public async Task Restore_OfAGameThatAPublishedVersionKept_ShouldGoOnWhereItWas(string kept)
    {
        // Arrange
        PageServer page = new(new FakeTimeProvider(), NullLogger<RoomHost>.Instance);

        // Act
        page.Restore(kept);

        // Assert
        await using IAsyncEnumerator<(string Screen, string? Room)> screens =
            page.Watch("K7WMQ3", CancellationToken.None).GetAsyncEnumerator();
        await screens.MoveNextAsync();
        JsonNode room = JsonNode.Parse(screens.Current.Screen)!;
        JsonNode table = room["table"]!;
        room["rules"]!["target"]!.GetValue<int>().ShouldBe(1500);
        room["seats"]!.AsArray().Skip(1).Select(seat => seat!["level"]!.GetValue<string>()).ShouldBe(["Beginner", "Strong", "Good"]);
        table["score"]!.ToJsonString().ShouldBe("""{"us":187,"them":50}""");
        table["moment"]!.GetValue<int>().ShouldBe(109);
        table["isTrickFull"]!.GetValue<bool>().ShouldBeTrue();
        table["count"].ShouldBeNull("there was no counting aid yet, so nobody has switched it on");
        table["hand"]!.AsArray().Select(card => card!["card"]!.GetValue<string>())
            .ShouldBe(["spades-8", "spades-jack", "clubs-9", "clubs-jack", "clubs-ace", "diamonds-8", "diamonds-10"]);
        ValuesOf(JsonNode.Parse(KeptByTheSecondVersion)).Except(ValuesOf(JsonNode.Parse(screens.Current.Room!)))
            .ShouldBeEmpty("a later version may keep more, but must not lose any of it");
    }

    [TestMethod]
    [DataRow(typeof(General), "None", "WhenBid", "Always")]
    [DataRow(typeof(AfterPassing), "MayBidAgain", "OutForThisRound")]
    [DataRow(typeof(NobodyBids), "NextSeatOpens", "SameSeatOpens")]
    [DataRow(typeof(Doubling), "None", "Sidi", "SidiAndBarrani")]
    [DataRow(typeof(SidiChance), "InTurn", "UntilNextSpeaks", "UntilOwnPass")]
    [DataRow(typeof(FirstCard), "Opener", "HighestBidder")]
    [DataRow(typeof(Undertrumping), "OnlyWithNothingElse", "WithoutLedSuit", "Always")]
    [DataRow(typeof(ElevenInUndenufe), "Six", "Ace")]
    [DataRow(typeof(Counting), "Tens", "Points")]
    [DataRow(typeof(Multiplies), "WholeResult", "BidOnly")]
    [DataRow(typeof(BothReachTarget), "RoundWinner", "HigherScore")]
    [DataRow(typeof(Speed), "Slow", "Normal", "Fast")]
    [DataRow(typeof(AiLevel), "Beginner", "Good", "Strong")]
    [DataRow(typeof(RulePreset), "House", "Published", "Custom")]
    public void Words_ThatAPublishedVersionWrites_ShouldStillBeUnderstood(Type setting, params string[] words) =>
        words.Except(Enum.GetNames(setting)).ShouldBeEmpty("a kept game or the settings in a browser may contain it");

    [TestMethod]
    public void Log_OfATableThatCannotGoOn_ShouldReachThePage()
    {
        // Arrange
        List<string> told = [];
        PageLog log = new(told.Add);

        // Act
        log.LogInformation("The table {Code} is open.", "ABC234");
        log.LogError(new InvalidOperationException("no answer"), "The table {Code} cannot go on.", "ABC234");

        // Assert
        told.ShouldHaveSingleItem().ShouldSatisfyAllConditions(
            text => text.ShouldStartWith("The table ABC234 cannot go on."),
            text => text.ShouldContain("no answer"));
    }

    // At a table the address alone does not say what somebody wants.
    private static string WishOf((string Request, object? Body) step) =>
        JsonSerializer.SerializeToNode(step.Body)?["do"] is { } command ? $"{step.Request} {command}" : step.Request;

    // The answer to every command and then the whole table, without what chance decides: the code, the names of the AIs and the cards.
    private static async Task<string[]> Visited(Func<string, string, string, Task<(int Status, string Body)>> send)
    {
        List<string> answers = [];
        string code = "NOROOM";

        foreach ((string request, object? body) in Visit)
        {
            string[] parts = request.Split(' ');
            string path = parts[1].Replace("{code}", code, StringComparison.Ordinal);
            (int status, string answer) = await send(parts[0], path, body is null ? "" : JsonSerializer.Serialize(body, ApiJson.Options));
            code = status == 200 && JsonNode.Parse(answer) is JsonObject { Count: 1 } opened ? opened["code"]!.GetValue<string>() : code;
            (_, string table) = await send("GET", $"/api/rooms/{code}", "");
            string said = status == (int)HttpStatusCode.BadRequest ? "not understood, in the server's own words" : WithoutChance(answer);
            string wish = WishOf((request, body));
            answers.Add($"{wish}: {status} {said} {WithoutChance(table)}".Replace(code, "CODE", StringComparison.Ordinal));
        }

        return [.. answers];
    }

    // Every value of a text with the way to it: `$.pace.speed = "Fast"`.
    private static IEnumerable<string> ValuesOf(JsonNode? node) => node switch
    {
        JsonObject parts => parts.SelectMany(part => ValuesOf(part.Value)),
        JsonArray items => items.SelectMany(ValuesOf),
        _ => [$"{node?.GetPath()} = {node?.ToJsonString()}"],
    };

    private static string WithoutChance(string answer)
    {
        if (answer == "" || JsonNode.Parse(answer) is not JsonObject { } screen || screen["seats"] is not JsonArray seats)
        {
            return answer;
        }

        foreach (JsonObject seat in seats.OfType<JsonObject>())
        {
            seat["name"] = (bool)seat["isFree"]! ? "KI" : seat["name"]!.DeepClone();

            foreach (string decidedByTheDeal in new[] { "isAsked", "lastCall", "lastBid", "playsFirst" })
            {
                seat.Remove(decidedByTheDeal);
            }
        }

        screen["table"] = screen["table"] is not null;

        return screen.ToJsonString();
    }
}
