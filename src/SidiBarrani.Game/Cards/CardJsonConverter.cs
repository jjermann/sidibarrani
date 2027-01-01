using System;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SidiBarrani.Game.Cards;

public sealed class CardJsonConverter : JsonConverter<Card>
{
    public override Card Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        Card.Parse(reader.GetString()!);

    public override void Write(Utf8JsonWriter writer, Card value, JsonSerializerOptions options) => writer.WriteStringValue(value.Code);
}
