using System.Text.Json;
using System.Text.Json.Serialization;

namespace SidiBarrani.Server.Http;

/// <summary>How requests are read and screens written, the same for the server and for the version inside the page.</summary>
public static class ApiJson
{
    public static readonly JsonSerializerOptions Options = Configured(new JsonSerializerOptions(JsonSerializerDefaults.Web));

    /// <summary>Whatever the app would never send is refused instead of guessed.</summary>
    public static JsonSerializerOptions Configured(JsonSerializerOptions options)
    {
        options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.NumberHandling = JsonNumberHandling.Strict;

        return options;
    }
}
