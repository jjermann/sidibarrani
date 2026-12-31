using System;
using System.Numerics;
using System.Runtime.InteropServices;

namespace SidiBarrani.Players.Networks;

/// <summary>
/// One layer: every output is a sum of all inputs, each times its weight, plus what is added to it. The weights lie row by row, one row
/// for each input: most inputs are zero, and their rows can be left out.
/// </summary>
public sealed class NetworkLayer(int outputs, float[] weights, float[] added)
{
    // The same weights, one row for each output: of a last layer only a few outputs are needed. Made when the first is asked for.
    private readonly Lazy<float[]> byOutput = new(() => Turned(weights, outputs));

    public int Outputs { get; } = outputs;

    public int Inputs => Weights.Length / Outputs;

    public float[] Weights { get; } = weights;

    public float[] Added { get; } = added;

    /// <summary>Adds the outputs for inputs of which the given ones are one and all others zero.</summary>
    public void AddMarks(ReadOnlySpan<short> marks, Span<float> values)
    {
        Add(Added, 1, values);

        foreach (short mark in marks)
        {
            Add(Weights.AsSpan(mark * Outputs, Outputs), 1, values);
        }
    }

    public void AddTo(ReadOnlySpan<float> seen, Span<float> values)
    {
        Add(Added, 1, values);

        for (int i = 0; i < seen.Length; i++)
        {
            if (seen[i] != 0)
            {
                Add(Weights.AsSpan(i * Outputs, Outputs), seen[i], values);
            }
        }
    }

    /// <summary>One output alone.</summary>
    public float Output(ReadOnlySpan<float> seen, int output)
    {
        ReadOnlySpan<float> row = byOutput.Value.AsSpan(output * seen.Length, seen.Length);
        ReadOnlySpan<Vector<float>> manyWeights = MemoryMarshal.Cast<float, Vector<float>>(row);
        ReadOnlySpan<Vector<float>> manySeen = MemoryMarshal.Cast<float, Vector<float>>(seen);
        Vector<float> sums = Vector<float>.Zero;

        for (int i = 0; i < manyWeights.Length; i++)
        {
            sums = Vector.FusedMultiplyAdd(manyWeights[i], manySeen[i], sums);
        }

        float sum = Vector.Sum(sums) + Added[output];

        for (int i = manyWeights.Length * Vector<float>.Count; i < row.Length; i++)
        {
            sum += row[i] * seen[i];
        }

        return sum;
    }

    /// <summary>Adds numbers, each times the same, to others: several at a time, as many as the processor can.</summary>
    public static void Add(ReadOnlySpan<float> row, float times, Span<float> values)
    {
        ReadOnlySpan<Vector<float>> manyWeights = MemoryMarshal.Cast<float, Vector<float>>(row);
        Span<Vector<float>> manyValues = MemoryMarshal.Cast<float, Vector<float>>(values);
        Vector<float> manyTimes = new(times);

        for (int i = 0; i < manyWeights.Length; i++)
        {
            manyValues[i] = Vector.FusedMultiplyAdd(manyWeights[i], manyTimes, manyValues[i]);
        }

        for (int i = manyWeights.Length * Vector<float>.Count; i < row.Length; i++)
        {
            values[i] += row[i] * times;
        }
    }

    private static float[] Turned(float[] weights, int outputs)
    {
        float[] turned = new float[weights.Length];
        int inputs = weights.Length / outputs;

        for (int i = 0; i < weights.Length; i++)
        {
            turned[((i % outputs) * inputs) + (i / outputs)] = weights[i];
        }

        return turned;
    }
}
