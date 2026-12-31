using System;
using System.Numerics;
using System.Runtime.InteropServices;

namespace SidiBarrani.Players.Networks;

/// <summary>One layer: every output is a sum of all inputs, each times its weight, plus what is added to it.</summary>
public sealed record NetworkLayer(int Inputs, float[] Weights, float[] Added)
{
    public float[] Values(float[] seen, bool isLast)
    {
        float[] values = new float[Added.Length];

        for (int i = 0; i < values.Length; i++)
        {
            float value = Added[i] + Sum(Weights.AsSpan(i * Inputs, Inputs), seen);
            values[i] = isLast ? value : Math.Max(0, value);
        }

        return values;
    }

    // Several numbers at a time, as many as the processor can.
    private static float Sum(ReadOnlySpan<float> weights, ReadOnlySpan<float> seen)
    {
        ReadOnlySpan<Vector<float>> manyWeights = MemoryMarshal.Cast<float, Vector<float>>(weights);
        ReadOnlySpan<Vector<float>> manySeen = MemoryMarshal.Cast<float, Vector<float>>(seen);
        Vector<float> sums = Vector<float>.Zero;

        for (int i = 0; i < manyWeights.Length; i++)
        {
            sums += manyWeights[i] * manySeen[i];
        }

        float sum = Vector.Sum(sums);

        for (int i = manyWeights.Length * Vector<float>.Count; i < weights.Length; i++)
        {
            sum += weights[i] * seen[i];
        }

        return sum;
    }
}
