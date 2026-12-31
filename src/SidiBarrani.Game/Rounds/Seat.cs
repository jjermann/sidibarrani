using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SidiBarrani.Game.Rounds;

/// <summary>A place at the table, 0 to 3 in playing order. Seats 0 and 2 are partners, 1 and 3 too.</summary>
[JsonConverter(typeof(SeatJsonConverter))]
public readonly record struct Seat(int Number)
{
    public const int Count = 4;

    public static readonly IReadOnlyList<Seat> All = [new(0), new(1), new(2), new(3)];

    public Seat Next => new((Number + 1) % Count);

    public Seat Partner => new((Number + 2) % Count);

    public Seat Previous => new((Number + 3) % Count);

    public Team Team => (Team)(Number % 2);

    /// <summary>How many places after <paramref name="other"/> this seat comes, 0 to 3.</summary>
    public int StepsAfter(Seat other) => (Number - other.Number + Count) % Count;

    public override string ToString() => Number.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

public sealed class SeatJsonConverter : JsonConverter<Seat>
{
    public override Seat Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) =>
        reader.GetInt32() is >= 0 and < Seat.Count and int number ? new(number) : throw new JsonException("There are seats 0 to 3.");

    public override void Write(Utf8JsonWriter writer, Seat value, JsonSerializerOptions options) => writer.WriteNumberValue(value.Number);
}
