using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;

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
    private static readonly WebApplicationFactory<Program> WithApp = Factory.WithWebHostBuilder(host => host.UseSetting("webroot", AppFiles.FullName));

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
    [Timeout(60_000)]
    public async Task Server_WhenPlayingAlone_ShouldLeadThroughAWholeRound()
    {
        // Arrange
        using HttpClient client = Factory.CreateClient();
        JsonNode opened = (await (await client.PostAsJsonAsync("/api/rooms/alone", new { name = "Anna" })).Content.ReadFromJsonAsync<JsonNode>())!;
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
                JsonNode? answer = table["pass"] ?? table["nothing"] ?? table["hand"]!.AsArray().Select(card => card!["answer"]).First(number => number is not null);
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
