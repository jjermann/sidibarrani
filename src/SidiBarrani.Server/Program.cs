using System;
using System.IO;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SidiBarrani.Rooms;
using SidiBarrani.Rooms.Api;
using SidiBarrani.Rooms.Screens;
using SidiBarrani.Server.Decks;
using SidiBarrani.Server.Http;

// The longest command, a new table with all its rules, takes less than one kilobyte.
const int LongestRequest = 16 * 1024;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(kestrel => kestrel.Limits.MaxRequestBodySize = LongestRequest);
builder.Services.AddOptions<RoomOptions>().Bind(builder.Configuration.GetSection("Rooms"))
    .Validate(options => options.IsComplete, "The section Rooms is missing or not complete.").ValidateOnStart();

// Open pages reconnect by themselves: nobody has to wait for them when the server stops.
builder.Services.Configure<HostOptions>(options => options.ShutdownTimeout = TimeSpan.FromSeconds(2));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<RoomRegistry>();
builder.Services.AddHostedService(services => services.GetRequiredService<RoomRegistry>());
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<RefusalHandler>();
builder.Services.ConfigureHttpJsonOptions(options => ApiJson.Configured(options.SerializerOptions));
builder.Services.AddOpenApi(ApiDescription.Configure);
builder.Services.AddHsts(options => options.MaxAge = TimeSpan.FromDays(365));
builder.Services.AddResponseCompression();

WebApplication app = builder.Build();
string decks = Path.GetFullPath(app.Configuration["Decks"] ?? Path.Combine(app.Environment.ContentRootPath, "..", "..", "decks"));

app.UseExceptionHandler();
app.UseAppFiles();

if (Directory.Exists(decks))
{
    app.UseDecks(decks);
}

if (app.Configuration["Alone"] is { } alone)
{
    app.UseHalfForAlone(Path.GetFullPath(alone));
}

// Only after the files: otherwise the fallback of the app would answer /app/ too.
app.UseRouting();

app.MapOpenApi();
app.MapGet("/api/decks", () => DeckCatalog.In(decks)).WithTags("Decks").WithName("ListDecks");
app.MapGet("/api/rules", () => RuleCatalog.Screen).WithTags("Rules").WithName("GetRules");
app.MapPost("/api/rules/check", (RulesChange change) => change.Check()).WithTags("Rules").WithName("CheckRules")
    .WithMetadata(RoomEndpoints.Refused(StatusCodes.Status409Conflict));
app.MapGet("/health", () => TypedResults.Ok()).ExcludeFromDescription();
app.MapRooms();
app.MapAppFallback();

await app.RunAsync();
