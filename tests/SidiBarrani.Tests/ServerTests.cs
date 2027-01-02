using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Rooms;
using SidiBarrani.Rooms.Api;
using SidiBarrani.Rooms.Screens;

namespace SidiBarrani.Tests;

/// <summary>The server as the app sees it: commands in, screens out.</summary>
[TestClass]
public sealed class ServerTests
{
    private static readonly WebApplicationFactory<Program> Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
        .UseSetting("Alone", "a folder that nobody has built yet")
        .UseSetting("Rooms:AiPause", "00:00:00")
        .UseSetting("Rooms:TrickPause", "00:00:00")
        .UseSetting("Rooms:SidiPause", "00:00:00.010"));

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    /// <summary>One person who plays at once, by the usual rules and with three strong AIs.</summary>
    private static readonly OpenRoomRequest ForOne = new(
        "",
        IsShared: false,
        IsReady: true,
        RulePreset.House,
        Rules: null,
        Levels: [AiLevel.Strong, AiLevel.Strong, AiLevel.Strong, AiLevel.Strong],
        Pace: null);

    private static readonly DirectoryInfo FriendsFiles = Directory.CreateTempSubdirectory("sidibarrani");
    private static readonly DirectoryInfo AloneFiles = Directory.CreateTempSubdirectory("sidibarrani");

    /// <summary>The same server with a tiny app to hand out, in its two halves.</summary>
    private static readonly WebApplicationFactory<Program> WithApp = Factory.WithWebHostBuilder(host => host
        .UseSetting("webroot", FriendsFiles.FullName)
        .UseSetting("Alone", AloneFiles.FullName));

    [ClassInitialize]
    public static void BuildApp(TestContext _)
    {
        File.WriteAllText(Path.Combine(FriendsFiles.FullName, "index.html"), "with friends");
        File.WriteAllText(Path.Combine(FriendsFiles.FullName, "main-K5JF3DDC.js"), new string('x', 5000));
        File.WriteAllText(Path.Combine(AloneFiles.FullName, "index.html"), "alone");
        File.WriteAllText(Path.Combine(AloneFiles.FullName, "main-7QXWB2MA.js"), new string('y', 5000));
        File.WriteAllText(Path.Combine(AloneFiles.FullName, "sw.js"), new string('z', 5000));
    }

    [ClassCleanup]
    public static void DeleteApp()
    {
        WithApp.Dispose();
        FriendsFiles.Delete(recursive: true);
        AloneFiles.Delete(recursive: true);
    }

    [TestMethod]
    public async Task Rules_ShouldBeOfferedWithWhatIsInForceAtANewTable()
    {
        // Arrange
        using HttpClient client = Factory.CreateClient();

        // Act
        JsonNode rules = (await client.GetFromJsonAsync<JsonNode>("/api/rules"))!;

        // Assert
        JsonArray settings = rules["settings"]!.AsArray();
        settings.Count.ShouldBeGreaterThan(10);

        foreach (JsonNode setting in settings.OfType<JsonNode>())
        {
            string inForce = rules["house"]![setting["key"]!.GetValue<string>()].ShouldNotBeNull().ToString();
            string[] options = [.. setting["options"]!.AsArray().Select(option => option!.ToString())];
            (options.Length == 0 ? ["true", "false"] : options).ShouldContain(inForce);
        }
    }

    [TestMethod]
    public async Task Decks_ShouldBeListedWithTheirSuitsAndTheDefaultFirst()
    {
        // Arrange
        using HttpClient client = Factory.CreateClient();

        // Act
        JsonNode[] decks = (await client.GetFromJsonAsync<JsonNode[]>("/api/decks"))!;

        // Assert
        decks[0]["key"]!.ToString().ShouldBe("french-jass");
        decks.ShouldAllBe(deck => deck["name"]!.ToString() != "" && deck["origin"]!.ToString() != "" && deck["licence"]!.ToString() != "");
        decks.Single(deck => deck["key"]!.ToString() == "swiss-hasle")["suits"]!.ToString().ShouldBe("Swiss");
    }

    [TestMethod]
    [DataRow("french-jass")]
    [DataRow("french-bellot")]
    [DataRow("swiss-hasle")]
    public async Task Deck_ShouldHaveAPictureOfEveryCardAndABackThatABrowserKeeps(string deck)
    {
        // Arrange
        using HttpClient client = Factory.CreateClient();
        IEnumerable<string> pictures = Enumerable.Range(0, Card.Count).Select(number => new Card(number).Code).Append("back");

        // Act
        HttpResponseMessage[] responses =
            await Task.WhenAll(pictures.Select(picture => client.GetAsync(new Uri($"/decks/{deck}/{picture}.webp", UriKind.Relative))));

        // Assert
        responses.ShouldAllBe(response => response.StatusCode == HttpStatusCode.OK);
        responses.ShouldAllBe(response => response.Headers.CacheControl!.MaxAge == TimeSpan.FromDays(1));
    }

    [TestMethod]
    [DataRow("""{ "do": "Sit", "name": "Anna", "seat": 7 }""", HttpStatusCode.BadRequest, "there is no seat 7")]
    [DataRow("""{ "do": "Sit", "seat": 1 }""", HttpStatusCode.BadRequest, "the name is missing")]
    [DataRow("""{ "do": "ChangeRules", "rules": { "doubling": 17 } }""", HttpStatusCode.BadRequest, "17 is no choice")]
    [DataRow("""{ "do": "ChangeLevels", "levels": ["Genius"] }""", HttpStatusCode.BadRequest, "there is no such level")]
    [DataRow("""{ "do": "Fly" }""", HttpStatusCode.BadRequest, "there is no such command")]
    [DataRow("null", HttpStatusCode.BadRequest, "it is none at all")]
    [DataRow("""{ "seat": 1 }""", HttpStatusCode.BadRequest, "it does not say what to do")]
    [DataRow("""{ "seat": 1, "do": "StandIn" }""", HttpStatusCode.Conflict, "it is understood in any order, but nobody is away")]
    [DataRow(
        """{ "do": "GiveAnswer", "answer": 5, "moment": 0 }""",
        HttpStatusCode.Conflict,
        "a card during the bidding is against the rules")]
    [DataRow("""{ "do": "GiveAnswer", "answer": 99999, "moment": 0 }""", HttpStatusCode.Conflict, "there is no such answer")]
    public async Task Server_WhenSomebodySendsWhatTheAppNeverWould_ShouldRefuseIt(string body, HttpStatusCode expected, string why)
    {
        // Arrange
        using HttpClient client = Factory.CreateClient();
        Uri commands = new($"{await PlayAlone(client)}/commands", UriKind.Relative);
        using StringContent content = new(body, Encoding.UTF8, "application/json");

        // Act
        HttpResponseMessage response = await client.PostAsync(commands, content);

        // Assert
        response.StatusCode.ShouldBe(expected, why);
    }

    [TestMethod]
    [DataRow(1_000, HttpStatusCode.NotFound, "it was read, but there is no such table")]
    [DataRow(16_384, HttpStatusCode.RequestEntityTooLarge, "no command is as long as that")]
    public async Task Server_WhenARequestIsTooLong_ShouldNotReadIt(int length, HttpStatusCode expected, string why)
    {
        // Arrange: the limit belongs to the real web server, which the other tests do without. It gets its port with the settings, because
        // UseKestrel would set it while the server may already be starting, and then fails.
        await using WebApplicationFactory<Program> real = Factory.WithWebHostBuilder(host => host.UseSetting("urls", "http://127.0.0.1:0"));
        real.UseKestrel();
        using HttpClient client = real.CreateClient();

        // Act
        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/rooms/NOROOM/commands",
            new { @do = "Sit", name = new string('a', length), seat = 0 });

        // Assert
        response.StatusCode.ShouldBe(expected, why);
    }

    [TestMethod]
    [Timeout(60_000)]
    public async Task Server_WhenPlayingAlone_ShouldLeadThroughAWholeRound()
    {
        // Arrange
        using HttpClient client = Factory.CreateClient();
        string room = await PlayAlone(client);
        using StreamReader stream = new(await client.GetStreamAsync(new Uri($"{room}/stream", UriKind.Relative)));

        // Act
        JsonNode? result = null;

        while (result is null && await stream.ReadLineAsync() is { } line)
        {
            if (!line.StartsWith("data:", StringComparison.Ordinal))
            {
                continue;
            }

            JsonNode? table = JsonNode.Parse(line[5..])!["table"];
            result = table?["result"];

            if (table is not null && (bool)table["isTrickFull"]!)
            {
                await client.PostAsJsonAsync($"{room}/commands", new { @do = "ClearTable", moment = (int)table["moment"]! });
            }
            else if (table is not null && result is null && (bool)table["isMyTurn"]!)
            {
                JsonNode? answer = table["pass"] ?? table["nothing"]
                    ?? table["hand"]!.AsArray().Select(card => card!["answer"]).First(number => number is not null);
                await client.PostAsJsonAsync(
                    $"{room}/commands",
                    new { @do = "GiveAnswer", answer = (int)answer!, moment = (int)table["moment"]! });
            }
        }

        // Assert
        result.ShouldNotBeNull();
    }

    [TestMethod]
    public async Task Table_ShouldStartWithWhatItsPersonChoseLast()
    {
        // Arrange
        using HttpClient client = Factory.CreateClient();
        AiLevel[] levels = [AiLevel.Strong, AiLevel.Good, AiLevel.Good, AiLevel.Beginner];
        Pace fast = new() { Speed = Speed.Fast, ClearByHand = false, CountAlong = true };

        // Act
        JsonNode byName = await ScreenOfNew(client, With(RulePreset.Published) with { Levels = levels, Pace = fast });
        JsonNode own = await ScreenOfNew(client, With(RulePreset.Custom, new RuleSet { Target = 500 }));
        HttpResponseMessage none = await client.PostAsJsonAsync("/api/rooms", With(RulePreset.Custom), Json);

        // Assert
        byName["preset"]!.ToString().ShouldBe("Published");
        byName["rules"]!["counting"]!.ToString().ShouldBe("Points");
        byName["seats"]!.AsArray().Select(seat => seat!["level"]!.ToString()).ShouldBe(levels.Select(level => $"{level}"));
        byName["pace"]!.ToJsonString().ShouldBe("""{"speed":"Fast","clearByHand":false,"countAlong":true}""");
        ((bool)byName["isPlaying"]!).ShouldBeFalse("friends are still to come");
        (own["preset"]!.ToString(), (int)own["rules"]!["target"]!).ShouldBe(("Custom", 500));
        none.StatusCode.ShouldBe(HttpStatusCode.Conflict, "own rules have to be told");

        static OpenRoomRequest With(RulePreset preset, RuleSet? rules = null) =>
            ForOne with { Name = "Anna", IsShared = true, IsReady = false, Preset = preset, Rules = rules };
    }

    [TestMethod]
    public async Task OwnRules_WhenChanged_ShouldComeBackPossibleAndByTheirName()
    {
        // Arrange
        using HttpClient client = Factory.CreateClient();
        RuleSet withoutBonus = RuleSet.House with { MatchBonus = false };

        // Act
        JsonNode own = await Check(RuleSet.House, withoutBonus);
        JsonNode published = await Check(withoutBonus, RuleSet.Published);
        HttpResponseMessage impossible = await Send(RuleSet.House, new RuleSet { Target = 17 });

        // Assert
        (own["preset"]!.ToString(), (bool)own["rules"]!["matchBonus"]!).ShouldBe(("Custom", false));
        own["rules"]!["general"]!.ToString().ShouldBe("None", "without the bonus for a Match there is no General");
        published["preset"]!.ToString().ShouldBe("Published");
        impossible.StatusCode.ShouldBe(HttpStatusCode.Conflict);

        async Task<JsonNode> Check(RuleSet before, RuleSet after) =>
            (await (await Send(before, after)).Content.ReadFromJsonAsync<JsonNode>())!;

        Task<HttpResponseMessage> Send(RuleSet before, RuleSet after) =>
            client.PostAsJsonAsync("/api/rules/check", new RulesChange(before, after), Json);
    }

    [TestMethod]
    public async Task Table_WhenItsRulesAreNotPossible_ShouldNotBeLeftBehind()
    {
        // Arrange
        using WebApplicationFactory<Program> atHome = Factory.WithWebHostBuilder(host => host.UseSetting("Rooms:ListsNewRooms", "true"));
        using HttpClient client = atHome.CreateClient();
        OpenRoomRequest possible = ForOne with { Name = "Anna", IsShared = true, IsReady = false };
        OpenRoomRequest impossible = possible with { Preset = RulePreset.Custom, Rules = new RuleSet { Target = 17 } };

        // Act
        HttpResponseMessage refused = await client.PostAsJsonAsync("/api/rooms", impossible, Json);
        JsonArray afterTheRefusal = (await client.GetFromJsonAsync<JsonArray>("/api/rooms"))!;
        await client.PostAsJsonAsync("/api/rooms", possible, Json);
        JsonArray afterwards = (await client.GetFromJsonAsync<JsonArray>("/api/rooms"))!;

        // Assert
        refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        afterTheRefusal.ShouldBeEmpty();
        afterwards.Count.ShouldBe(1);
    }

    [TestMethod]
    [DataRow("/index.html", "no-cache")]
    [DataRow("/tisch/ABC234", "no-cache")]
    [DataRow("/main-K5JF3DDC.js", "public, max-age=31536000, immutable")]
    [DataRow("/app/", "no-cache")]
    [DataRow("/app/sw.js", "no-cache")]
    [DataRow("/app/main-7QXWB2MA.js", "public, max-age=31536000, immutable")]
    public async Task App_ShouldBeAskedForAgainUnlessItsNameSaysWhatIsInIt(string path, string caching)
    {
        // Arrange
        using HttpClient client = AsInOperation();
        client.DefaultRequestHeaders.Add("Accept-Encoding", "br");

        // Act
        HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl!.ToString().ShouldBe(caching);
        response.Content.Headers.ContentEncoding.ShouldBe(["br"]);
    }

    [TestMethod]
    [DataRow("/", "with friends")]
    [DataRow("/tisch/ABC234", "with friends")]
    [DataRow("/apple", "with friends")]
    [DataRow("/app/tisch/ABC234", "with friends")]
    [DataRow("/app/", "alone")]
    [DataRow("/app", "alone")]
    public async Task App_ShouldLeadToTheHalfOfTheAddress(string path, string expected)
    {
        // Arrange
        using HttpClient client = AsInOperation();

        // Act
        HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative));

        // Assert
        (await response.Content.ReadAsStringAsync()).ShouldBe(expected);
        response.RequestMessage!.RequestUri!.AbsolutePath.ShouldBe(path == "/app" ? "/app/" : path, "its files are looked for from there");
    }

    [TestMethod]
    public async Task HalfForAlone_BeforeSomebodyHasBuiltIt_ShouldSayHow()
    {
        // Arrange: as in development, where only the half for friends is built by itself
        using HttpClient client = Factory.CreateClient();

        // Act
        string answer = await client.GetStringAsync(new Uri("/app/", UriKind.Relative));

        // Assert
        answer.ShouldContain("docker build --target alone --output artifacts/alone .");
    }

    [TestMethod]
    [DataRow("/")]
    [DataRow("/main-K5JF3DDC.js")]
    [DataRow("/tisch/ABC234")]
    [DataRow("/app/tisch/ABC234")]
    [DataRow("/app/", "script-src 'self' 'wasm-unsafe-eval'")]
    [DataRow("/app/main-7QXWB2MA.js", "script-src 'self' 'wasm-unsafe-eval'")]
    public async Task App_ShouldTellTheBrowserWhatAPageMayDo(string path, params string[] onlyThere)
    {
        // Arrange
        using HttpClient client = AsInOperation();

        // Act
        HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative));

        // Assert
        Header("Content-Security-Policy").Split("; ").ShouldBe(
            [
                "default-src 'self'",
                "style-src 'self' 'unsafe-inline'",
                "object-src 'none'",
                "base-uri 'self'",
                "form-action 'self'",
                "frame-ancestors 'none'",
                .. onlyThere,
            ]);
        Header("Strict-Transport-Security").ShouldBe("max-age=31536000");
        Header("X-Content-Type-Options").ShouldBe("nosniff");
        Header("Referrer-Policy").ShouldBe("same-origin");
        Header("Permissions-Policy").ShouldBe("camera=(), microphone=(), geolocation=()");

        string Header(string name) => response.Headers.GetValues(name).ShouldHaveSingleItem();
    }

    [TestMethod]
    public async Task Api_WhenTheAddressIsUnknown_ShouldNotAnswerWithTheApp()
    {
        using HttpClient client = WithApp.CreateClient();

        HttpResponseMessage response = await client.GetAsync(new Uri("/api/nothing", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [TestMethod]
    public async Task Server_WhenARoomIsUnknown_ShouldSaySo()
    {
        using HttpClient client = Factory.CreateClient();

        HttpResponseMessage response = await client.GetAsync(new Uri("/api/rooms/NOROOM", UriKind.Relative));

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.Content.ReadFromJsonAsync<JsonNode>())!["refusal"]!.GetValue<string>().ShouldBe("RoomNotFound");
    }

    private static Task<string> PlayAlone(HttpClient client) => Open(client, ForOne);

    private static async Task<JsonNode> ScreenOfNew(HttpClient client, OpenRoomRequest request) =>
        (await client.GetFromJsonAsync<JsonNode>(await Open(client, request)))!;

    // The address of the new table.
    private static async Task<string> Open(HttpClient client, OpenRoomRequest request)
    {
        HttpResponseMessage opened = await client.PostAsJsonAsync("/api/rooms", request, Json);

        return $"/api/rooms/{(await opened.Content.ReadFromJsonAsync<RoomOpened>())!.Code}";
    }

    // With HTTPS and a name of its own. That changes what the server does: it may leave files uncompressed then, and it never asks for HTTPS
    // on localhost, where that would count for everything else on the computer.
    private static HttpClient AsInOperation() => WithApp.CreateClient(new() { BaseAddress = new Uri("https://sidi.example.ch") });
}
