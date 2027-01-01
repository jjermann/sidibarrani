using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Server.Http;

namespace SidiBarrani.Tests;

/// <summary>The server as the app sees it: commands in, screens out.</summary>
[TestClass]
public sealed class ServerTests
{
    private static readonly WebApplicationFactory<Program> Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
        .UseSetting("Rooms:AiPause", "00:00:00")
        .UseSetting("Rooms:TrickPause", "00:00:00")
        .UseSetting("Rooms:SidiPause", "00:00:00.010"));

    private static readonly DirectoryInfo AppFiles = Directory.CreateTempSubdirectory("sidibarrani");

    /// <summary>The same server with a tiny app to hand out.</summary>
    private static readonly WebApplicationFactory<Program> WithApp =
        Factory.WithWebHostBuilder(host => host.UseSetting("webroot", AppFiles.FullName));

    [ClassInitialize]
    public static void BuildApp(TestContext _)
    {
        File.WriteAllText(Path.Combine(AppFiles.FullName, "index.html"), "start");
        File.WriteAllText(Path.Combine(AppFiles.FullName, "main-K5JF3DDC.js"), new string('x', 5000));
    }

    [ClassCleanup]
    public static void DeleteApp()
    {
        WithApp.Dispose();
        AppFiles.Delete(recursive: true);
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
    public async Task Decks_ShouldBeListedWithTheirPicturesAndTheDefaultFirst()
    {
        // Arrange
        using HttpClient client = Factory.CreateClient();

        // Act
        JsonNode[] decks = (await client.GetFromJsonAsync<JsonNode[]>("/api/decks"))!;
        HttpResponseMessage picture = await client.GetAsync($"/decks/{decks[0]["key"]}/hearts-6.webp");

        // Assert
        decks[0]["key"]!.ToString().ShouldBe("french-jass");
        decks.ShouldAllBe(deck => deck["name"]!.ToString() != "" && deck["licence"]!.ToString() != "");
        picture.StatusCode.ShouldBe(HttpStatusCode.OK);
        picture.Headers.CacheControl!.MaxAge.ShouldBe(TimeSpan.FromDays(1));
    }

    [TestMethod]
    [DataRow("PUT", "me", """{ "name": "Anna", "seat": 7 }""", HttpStatusCode.BadRequest, "there is no seat 7")]
    [DataRow("PUT", "me", """{ "seat": 1 }""", HttpStatusCode.BadRequest, "the name is missing")]
    [DataRow("PUT", "rules", """{ "doubling": 17 }""", HttpStatusCode.BadRequest, "17 is no choice")]
    [DataRow("PUT", "seats/2/ai", """{ "level": "Genius" }""", HttpStatusCode.BadRequest, "there is no such level")]
    [DataRow(
        "POST",
        "me/answers",
        """{ "answer": 5, "moment": 0 }""",
        HttpStatusCode.Conflict,
        "a card during the bidding is against the rules")]
    [DataRow("POST", "me/answers", """{ "answer": 99999, "moment": 0 }""", HttpStatusCode.Conflict, "there is no such answer")]
    public async Task Server_WhenSomebodySendsWhatTheAppNeverWould_ShouldRefuseIt(
        string method,
        string path,
        string body,
        HttpStatusCode expected,
        string why)
    {
        // Arrange
        using HttpClient client = Factory.CreateClient();
        HttpResponseMessage opened = await client.PostAsJsonAsync("/api/rooms/alone", new { name = "Anna" });
        string code = (await opened.Content.ReadFromJsonAsync<RoomOpened>())!.Code;
        using HttpRequestMessage request = new(new HttpMethod(method), $"/api/rooms/{code}/{path}")
        { Content = new StringContent(body, Encoding.UTF8, "application/json") };

        // Act
        HttpResponseMessage response = await client.SendAsync(request);

        // Assert
        response.StatusCode.ShouldBe(expected, why);
    }

    [TestMethod]
    [Timeout(60_000)]
    public async Task Server_WhenPlayingAlone_ShouldLeadThroughAWholeRound()
    {
        // Arrange
        using HttpClient client = Factory.CreateClient();
        JsonNode opened = (await (await client.PostAsJsonAsync("/api/rooms/alone", new { name = "Anna" })).Content
            .ReadFromJsonAsync<JsonNode>())!;
        string room = $"/api/rooms/{opened["code"]}";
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
                await client.PostAsJsonAsync($"{room}/table/clear", new { moment = (int)table["moment"]! });
            }
            else if (table is not null && result is null && (bool)table["isMyTurn"]!)
            {
                JsonNode? answer = table["pass"] ?? table["nothing"]
                    ?? table["hand"]!.AsArray().Select(card => card!["answer"]).First(number => number is not null);
                await client.PostAsJsonAsync($"{room}/me/answers", new { answer = (int)answer!, moment = (int)table["moment"]! });
            }
        }

        // Assert
        result.ShouldNotBeNull();
    }

    [TestMethod]
    [DataRow("/index.html", "no-cache")]
    [DataRow("/tisch/ABC234", "no-cache")]
    [DataRow("/main-K5JF3DDC.js", "public, max-age=31536000, immutable")]
    public async Task App_ShouldBeAskedForAgainUnlessItsNameSaysWhatIsInIt(string path, string caching)
    {
        // Arrange
        using HttpClient client = WithApp.CreateClient();
        client.DefaultRequestHeaders.Add("Accept-Encoding", "br");

        // Act
        HttpResponseMessage response = await client.GetAsync(new Uri(path, UriKind.Relative));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.CacheControl!.ToString().ShouldBe(caching);
        response.Content.Headers.ContentEncoding.ShouldBe(["br"]);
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
}
