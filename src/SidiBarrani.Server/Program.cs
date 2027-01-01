using System;
using System.IO;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using SidiBarrani.Server.Decks;
using SidiBarrani.Server.Http;
using SidiBarrani.Server.Rooms;
using SidiBarrani.Server.Screens;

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
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    options.SerializerOptions.RespectNullableAnnotations = true;
    options.SerializerOptions.RespectRequiredConstructorParameters = true;
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
});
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

app.MapOpenApi();
app.MapGet("/api/decks", () => DeckCatalog.In(decks)).WithTags("Decks").WithName("ListDecks");
app.MapGet("/api/rules", () => RuleCatalog.Screen).WithTags("Rules").WithName("GetRules");
app.MapGet("/health", () => TypedResults.Ok()).ExcludeFromDescription();
app.MapRooms();
app.MapAppFallback();

await app.RunAsync();
