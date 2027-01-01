using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace SidiBarrani.Rooms.Api;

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
        options.AllowOutOfOrderMetadataProperties = true;
        options.TypeInfoResolver = (options.TypeInfoResolver ?? new DefaultJsonTypeInfoResolver()).WithAddedModifier(RefuseNamelessCommand);

        return options;
    }

    // Without this the serializer takes a command that does not say what to do for a mistake in our code, and not in the request.
    private static void RefuseNamelessCommand(JsonTypeInfo type)
    {
        if (type.Type == typeof(RoomCommand))
        {
            type.CreateObject = () => throw new JsonException("A command says what to do.");
        }
    }
}
