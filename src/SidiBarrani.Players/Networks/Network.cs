using System;
using System.Collections.Generic;
using System.IO;

namespace SidiBarrani.Players.Networks;

/// <summary>A trained network: layers of numbers from a file, worked out by multiplying and adding, without any library.</summary>
public sealed class Network
{
    private Network(IReadOnlyList<NetworkLayer> layers)
    {
        Layers = layers;
    }

    public IReadOnlyList<NetworkLayer> Layers { get; }

    public static Network Read(Stream file)
    {
        using BinaryReader reader = new(file);
        NetworkLayer[] layers = new NetworkLayer[reader.ReadInt32()];

        for (int i = 0; i < layers.Length; i++)
        {
            int inputs = reader.ReadInt32();
            int outputs = reader.ReadInt32();
            layers[i] = new NetworkLayer(inputs, Numbers(reader, inputs * outputs), Numbers(reader, outputs));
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
            writer.Write(layer.Added.Length);
            Array.ForEach(layer.Weights, number => writer.Write((Half)number));
            Array.ForEach(layer.Added, number => writer.Write((Half)number));
        }
    }

    public float[] Values(ReadOnlySpan<float> seen)
    {
        float[] values = seen.ToArray();

        for (int i = 0; i < Layers.Count; i++)
        {
            values = Layers[i].Values(values, isLast: i == Layers.Count - 1);
        }

        return values;
    }

    // Half the size of the usual numbers, and more than exact enough.
    private static float[] Numbers(BinaryReader reader, int count)
    {
        float[] numbers = new float[count];

        for (int i = 0; i < count; i++)
        {
            numbers[i] = (float)reader.ReadHalf();
        }

        return numbers;
    }
}
