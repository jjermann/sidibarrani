using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;

namespace SidiBarrani.Server.Rooms;

/// <summary>Writes every finished round into a file, one line each and one file for a table and day. No names: only where an AI sat.</summary>
public sealed class RoundLog(string folder, TimeProvider time)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    private string Folder { get; } = Directory.CreateDirectory(folder).FullName;

    private TimeProvider Time { get; } = time;

    public void Note(Room before, Room after)
    {
        if (before.Game is { Round.IsOver: true } || after.Game is not { Round.IsOver: true } game)
        {
            return;
        }

        DateTimeOffset now = Time.GetLocalNow();
        TeamPoints written = game.Round.Result?.Score ?? default;
        Line line = new(
            now,
            game.Finished.Count + 1,
            game.Rules,
            game.Score.Minus(written),
            written,
            [.. Seat.All.Select(after.AiOf)],
            KeptRound.Of(game.Round));
        File.AppendAllText(
            Path.Combine(Folder, $"{now:yyyy-MM-dd}-{after.Code}.jsonl"),
            JsonSerializer.Serialize(line, Json) + Environment.NewLine);
    }

    /// <param name="At">When the round ended.</param>
    /// <param name="Number">Which round of its game it was.</param>
    /// <param name="Rules">The rules of the table.</param>
    /// <param name="Score">The score before the round.</param>
    /// <param name="Written">What it added for each team.</param>
    /// <param name="Ais">For every seat how its AI plays, or null for a person.</param>
    /// <param name="Round">All it takes to play it again.</param>
    private sealed record Line(
        DateTimeOffset At,
        int Number,
        RuleSet Rules,
        TeamPoints Score,
        TeamPoints Written,
        IReadOnlyList<AiSettings?> Ais,
        KeptRound Round);
}
