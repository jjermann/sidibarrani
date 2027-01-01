using System;
using System.Threading.Tasks;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Training;

/// <summary>
/// Many sights for the graphics card. It is filled thousands of times, so it keeps its memory: arrays of this size would be the garbage
/// collector's main work.
/// </summary>
public sealed class SightBuffer
{
    private short[] marks = [];
    private int[] counts = [];

    public int Count { get; private set; }

    /// <summary>The lists of the four suits of all sights, one after the other, and those of the tables.</summary>
    public Lists Suits { get; } = new();

    public Lists Tables { get; } = new();

    public void Begin(int count)
    {
        Count = count;

        if (counts.Length < count * Sight.Lists)
        {
            counts = new int[count * Sight.Lists * 5 / 4];
            marks = new short[counts.Length * Sight.MostMarks];
        }
    }

    public void Put(int index, Sight sight)
    {
        for (int list = 0; list < Sight.Lists; list++)
        {
            int at = (index * Sight.Lists) + list;
            ReadOnlySpan<short> own = sight[list];
            counts[at] = own.Length;
            own.CopyTo(marks.AsSpan(at * Sight.MostMarks));
        }
    }

    /// <summary>Brings the lists together once all sights are in.</summary>
    public void Close()
    {
        Suits.Fill(this, first: 0, perSight: Sight.Lists - 1);
        Tables.Fill(this, first: Sight.Lists - 1, perSight: 1);
    }

    /// <summary>Lists of different lengths, one after the other.</summary>
    public sealed class Lists
    {
        public short[] Marks { get; private set; } = [];

        /// <summary>Where each list begins, and at the end how long they are together.</summary>
        public int[] Starts { get; private set; } = [];

        public int Count { get; private set; }

        public void Fill(SightBuffer buffer, int first, int perSight)
        {
            Count = buffer.Count * perSight;

            if (Starts.Length <= Count)
            {
                Starts = new int[(Count * 5 / 4) + 1];
            }

            for (int i = 0; i < Count; i++)
            {
                Starts[i + 1] = Starts[i] + buffer.counts[(i / perSight * Sight.Lists) + first + (i % perSight)];
            }

            if (Marks.Length < Starts[Count])
            {
                Marks = new short[Starts[Count] * 5 / 4];
            }

            Parallel.For(0, buffer.Count, sight =>
            {
                for (int list = 0; list < perSight; list++)
                {
                    int from = (sight * Sight.Lists) + first + list;
                    int to = Starts[(sight * perSight) + list];
                    buffer.marks.AsSpan(from * Sight.MostMarks, buffer.counts[from]).CopyTo(Marks.AsSpan(to));
                }
            });
        }
    }
}
