using System;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace SidiBarrani.Players.Networks;

/// <summary>
/// One layer: every output is a sum of all inputs, each times its weight, plus what is added to it. The weights lie row by row, one row
/// for each input: most inputs are zero, and their rows can be left out. A thought at the table asks it a hundred thousand times: this one
/// file prefers speed over style.
/// </summary>
/// <remarks>
/// It works out a block of outputs at a time, four times as many numbers as the processor takes in one go. So the sums stay in the
/// processor while all inputs pass by, instead of going to memory and back for each of them.
/// It multiplies and adds by estimate: a browser cannot round only once, and would work that out number by number, many times slower.
/// </remarks>
public sealed class NetworkLayer(int outputs, float[] weights, float[] added)
{
    private static readonly int Lane = Vector<float>.Count;
    private static readonly int Block = 4 * Lane;

    // The same weights, one row for each output: of a last layer only a few outputs are needed. Made when the first is asked for.
    private readonly Lazy<float[]> byOutput = new(() => Turned(weights, outputs));

    public int Outputs { get; } = outputs;

    public int Inputs => Weights.Length / Outputs;

    public float[] Weights { get; } = weights;

    public float[] Added { get; } = added;

    /// <summary>Adds the outputs for inputs of which the given ones are one and all others zero.</summary>
    public void AddMarks(ReadOnlySpan<short> marks, Span<float> values)
    {
        Span<int> inputs = stackalloc int[marks.Length];
        Span<float> ones = stackalloc float[marks.Length];
        ones.Fill(1);

        for (int i = 0; i < marks.Length; i++)
        {
            inputs[i] = marks[i];
        }

        AddRows(inputs, ones, values);
    }

    public void AddTo(ReadOnlySpan<float> seen, Span<float> values)
    {
        Span<int> inputs = stackalloc int[seen.Length];
        Span<float> times = stackalloc float[seen.Length];
        int count = 0;

        for (int i = 0; i < seen.Length; i++)
        {
            inputs[count] = i;
            times[count] = seen[i];
            count += seen[i] != 0 ? 1 : 0;
        }

        AddRows(inputs[..count], times[..count], values);
    }

    /// <summary>One output alone.</summary>
    public float Output(ReadOnlySpan<float> seen, int output)
    {
        ReadOnlySpan<float> row = byOutput.Value.AsSpan(output * seen.Length, seen.Length);
        Vector<float> sums = Vector<float>.Zero;
        int i = 0;

        for (; i + Lane <= row.Length; i += Lane)
        {
            sums = Vector.MultiplyAddEstimate(new Vector<float>(row[i..]), new Vector<float>(seen[i..]), sums);
        }

        float sum = Vector.Sum(sums) + Added[output];

        for (; i < row.Length; i++)
        {
            sum += row[i] * seen[i];
        }

        return sum;
    }

    /// <summary>Adds numbers to others.</summary>
    public static void Add(ReadOnlySpan<float> numbers, float times, Span<float> values)
    {
        int i = 0;

        for (; i + Lane <= numbers.Length; i += Lane)
        {
            Vector.MultiplyAddEstimate(new Vector<float>(numbers[i..]), new Vector<float>(times), new Vector<float>(values[i..]))
                .CopyTo(values[i..]);
        }

        for (; i < numbers.Length; i++)
        {
            values[i] += numbers[i] * times;
        }
    }

    private void AddRows(ReadOnlySpan<int> inputs, ReadOnlySpan<float> times, Span<float> values)
    {
        int output = 0;

        for (; output + Block <= Outputs; output += Block)
        {
            AddBlock(output, inputs, times, values.Slice(output, Block));
        }

        for (; output < Outputs; output++)
        {
            float sum = Added[output];

            for (int i = 0; i < inputs.Length; i++)
            {
                sum += Weights[(inputs[i] * Outputs) + output] * times[i];
            }

            values[output] += sum;
        }
    }

    private void AddBlock(int output, ReadOnlySpan<int> inputs, ReadOnlySpan<float> times, Span<float> values)
    {
        ReadOnlySpan<float> always = Added.AsSpan(output, Block);
        Vector<float> first = new Vector<float>(values) + new Vector<float>(always);
        Vector<float> second = new Vector<float>(values[Lane..]) + new Vector<float>(always[Lane..]);
        Vector<float> third = new Vector<float>(values[(2 * Lane)..]) + new Vector<float>(always[(2 * Lane)..]);
        Vector<float> fourth = new Vector<float>(values[(3 * Lane)..]) + new Vector<float>(always[(3 * Lane)..]);
        ref float weights = ref Weights[output];

        for (int i = 0; i < inputs.Length; i++)
        {
            // Without looking each time whether the row is still inside: inputs are never more than the rows.
            ref float row = ref Unsafe.Add(ref weights, inputs[i] * Outputs);
            Vector<float> often = new(times[i]);
            first = Vector.MultiplyAddEstimate(Vector.LoadUnsafe(ref row), often, first);
            second = Vector.MultiplyAddEstimate(Vector.LoadUnsafe(ref row, (nuint)Lane), often, second);
            third = Vector.MultiplyAddEstimate(Vector.LoadUnsafe(ref row, (nuint)(2 * Lane)), often, third);
            fourth = Vector.MultiplyAddEstimate(Vector.LoadUnsafe(ref row, (nuint)(3 * Lane)), often, fourth);
        }

        first.CopyTo(values);
        second.CopyTo(values[Lane..]);
        third.CopyTo(values[(2 * Lane)..]);
        fourth.CopyTo(values[(3 * Lane)..]);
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
