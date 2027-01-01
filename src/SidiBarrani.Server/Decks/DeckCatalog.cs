using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SidiBarrani.Server.Decks;

/// <summary>
/// What a deck says about itself in its deck.json. It needs corners if its own numbers are too small to be read on a phone.
/// </summary>
public sealed record DeckDescription(string Name, string Origin, string Licence, bool NeedsCorners = false);

public sealed record Deck(string Key, string Name, string Origin, string Licence, bool NeedsCorners);

/// <summary>The decks in the deck folder. A new folder is a new deck; the default comes first.</summary>
public static class DeckCatalog
{
    private const string DefaultKey = "french-jass";

    public static IReadOnlyList<Deck> In(string folder) =>
        [.. Directory.EnumerateDirectories(folder)
            .Where(deck => File.Exists(Path.Combine(deck, "deck.json")))
            .Select(Read)
            .OrderByDescending(deck => deck.Key == DefaultKey)
            .ThenBy(deck => deck.Key, System.StringComparer.Ordinal)];

    private static Deck Read(string folder)
    {
        DeckDescription description = JsonSerializer.Deserialize<DeckDescription>(
            File.ReadAllText(Path.Combine(folder, "deck.json")),
            JsonSerializerOptions.Web)!;

        return new Deck(Path.GetFileName(folder), description.Name, description.Origin, description.Licence, description.NeedsCorners);
    }
}
