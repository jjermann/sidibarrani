using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;

namespace SidiBarrani.Server.Http;

/// <summary>The built app and the decks as the server hands them out, together with the API.</summary>
public static class AppFiles
{
    // The build names a file after its content, so a file of that name never changes.
    private static readonly Regex BuildFile = new(@"-[A-Z0-9]{8}\.(js|css)$", RegexOptions.Compiled);

    // Without a header a browser guesses, keeps an old start page after an update and asks for a script that is gone.
    private static readonly StaticFileOptions Options = new()
    {
        OnPrepareResponse = served => served.Context.Response.Headers.CacheControl =
            BuildFile.IsMatch(served.File.Name) ? "public, max-age=31536000, immutable" : "no-cache",
    };

    // The pictures of a deck hardly ever change, and a white card on the table is worse than an old one for a day.
    private const string DeckCaching = "public, max-age=86400";

    extension(WebApplication app)
    {
        public void UseDecks(string folder) => app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider = new PhysicalFileProvider(folder),
            RequestPath = "/decks",
            OnPrepareResponse = served => served.Context.Response.Headers.CacheControl = DeckCaching,
        });

        public void UseAppFiles()
        {
            app.UseResponseCompression();
            app.UseDefaultFiles();
            app.UseStaticFiles(Options);
        }

        /// <summary>Every other address belongs to the app, except in the API: there it is a mistake.</summary>
        public void MapAppFallback()
        {
            app.MapFallback("/api/{**rest}", () => TypedResults.NotFound());
            app.MapFallbackToFile("index.html", Options);
        }
    }
}
