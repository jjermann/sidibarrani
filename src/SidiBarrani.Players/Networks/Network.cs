using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;

namespace SidiBarrani.Players.Networks;

/// <summary>
/// A trained network: layers of numbers from a file. One part looks at each of the four suits, always with the same weights, one at the
/// table as a whole; then they tell each other what they have found, once or several times. How it is worked out: <see cref="Look"/>.
/// </summary>
public sealed class Network
{
    // What it says about a suit: for each height what a bid brings, for each card who may hold it.
    public const int Heights = 32;
    public const int Others = 3;
    public const int OfSuit = Heights + (Card.RanksPerSuit * Others);

    // What it says about the table: what the four other calls bring, and the bids without trump.
    public const int OtherCalls = 4;
    public const int OfTable = OtherCalls + (2 * Heights);

    // A network for the tricks says of a suit what each of its cards is worth, and who may hold it; of the table what the round will bring.
    public const int OfSuitInTricks = Card.RanksPerSuit + (Card.RanksPerSuit * Others);
    public const int OfTableInTricks = 1;

    /// <summary>All answers but the cards.</summary>
    public static readonly int Calls = Answer.Count - Card.Count;

    /// <summary>All suits together count so much where they are added up, or they would drown the table.</summary>
    public const float ShareOfSuits = 0.5f;

    private const int LayersPerExchange = 3;

    private readonly IReadOnlyList<NetworkLayer> layers;

    private Network(IReadOnlyList<NetworkLayer> layers)
    {
        this.layers = layers;
        Exchanges = [.. layers.Skip(2).SkipLast(2).Chunk(LayersPerExchange).Select(three => new Exchange(three[0], three[1], three[2]))];
    }

    public NetworkLayer Suit => layers[0];

    public NetworkLayer Table => layers[1];

    public IReadOnlyList<Exchange> Exchanges { get; }

    public NetworkLayer LastOfSuit => layers[^2];

    public NetworkLayer LastOfTable => layers[^1];

    public int Width => Suit.Outputs;

    public static Network Read(Stream file)
    {
        using BinaryReader reader = new(file);
        NetworkLayer[] layers = new NetworkLayer[reader.ReadInt32()];

        for (int i = 0; i < layers.Length; i++)
        {
            int inputs = reader.ReadInt32();
            int outputs = reader.ReadInt32();
            layers[i] = new NetworkLayer(outputs, Numbers(reader, inputs * outputs), Numbers(reader, outputs));
        }

        return new Network(layers);
    }

    /// <summary>Writes what <see cref="Read"/> reads.</summary>
    public static void Write(Stream file, IReadOnlyList<NetworkLayer> layers)
    {
        using BinaryWriter writer = new(file);
        writer.Write(layers.Count);

        foreach (NetworkLayer layer in layers)
        {
            writer.Write(layer.Inputs);
            writer.Write(layer.Outputs);
            Array.ForEach(layer.Weights, number => writer.Write((Half)number));
            Array.ForEach(layer.Added, number => writer.Write((Half)number));
        }
    }

    // Half the size of the usual numbers, and more than exact enough. All at once: one by one a page would stand still for more than a
    // second.
    private static float[] Numbers(BinaryReader reader, int count)
    {
        Half[] numbers = new Half[count];
        reader.ReadExactly(MemoryMarshal.AsBytes(numbers.AsSpan()));

        return Array.ConvertAll(numbers, number => (float)number);
    }

    /// <summary>What a suit makes of itself, and what both the suits and the table make of all suits and the table together.</summary>
    public sealed record Exchange(NetworkLayer Own, NetworkLayer ToSuits, NetworkLayer ToTable);
}
