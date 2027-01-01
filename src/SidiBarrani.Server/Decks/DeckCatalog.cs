using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SidiBarrani.Server.Decks;

/// <summary>The suits on the cards of a deck. The app has names and symbols for each kind; the game does not know the difference.</summary>
public enum DeckSuits
{
    French,
    Swiss,
}

/// <summary>What a deck says about itself in its deck.json. Players read its name, origin and licence, so they are in German.</summary>
public sealed record DeckDescription(string Name, string Origin, string Licence, DeckSuits Suits = DeckSuits.French);

public sealed record Deck(string Key, string Name, string Origin, string Licence, DeckSuits Suits);

/// <summary>The decks in the deck folder. A new folder is a new deck; the default comes first.</summary>
public static class DeckCatalog
{
    private const string DefaultKey = "french-jass";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static IReadOnlyList<Deck> In(string folder) =>
        [.. Directory.EnumerateDirectories(folder)
            .Where(deck => File.Exists(Path.Combine(deck, "deck.json")))
            .Select(Read)
            .OrderByDescending(deck => deck.Key == DefaultKey)
            .ThenBy(deck => deck.Key, System.StringComparer.Ordinal)];

    private static Deck Read(string folder)
    {
        DeckDescription description =
            JsonSerializer.Deserialize<DeckDescription>(File.ReadAllText(Path.Combine(folder, "deck.json")), Json)!;

        return new Deck(Path.GetFileName(folder), description.Name, description.Origin, description.Licence, description.Suits);
    }
}
