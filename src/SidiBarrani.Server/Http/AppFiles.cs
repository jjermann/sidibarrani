using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace SidiBarrani.Server.Http;

/// <summary>The built app as the server hands it out, together with the API.</summary>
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

    extension(WebApplication app)
    {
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
