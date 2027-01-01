using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace SidiBarrani.Players;

/// <summary>
/// The workers of all AIs that think at the same time: so many together, however many tables there are. Whoever thinks alone has them all,
/// otherwise the AIs take turns.
/// </summary>
public sealed class Workers(int count)
{
    private readonly SemaphoreSlim free = new(count);

    public int Count { get; } = count;

    /// <summary>Has as many tasks done as fit into the time. Waiting until a worker is free takes from the same time.</summary>
    /// <param name="tasks">How many tasks there are.</param>
    /// <param name="time">How long all of it may take; a task that has begun is finished.</param>
    /// <param name="work">Does the task of a number. It is told which worker does it: none does two at once.</param>
    /// <param name="ct">Ends it early, because nobody needs the result any more.</param>
    public void Share(int tasks, TimeSpan time, Action<int, int> work, CancellationToken ct = default)
    {
        Stopwatch clock = Stopwatch.StartNew();
        int hired = Hire(time, ct);

        if (hired == 0)
        {
            return;
        }

        try
        {
            Parallel.For(0, hired, new ParallelOptions { MaxDegreeOfParallelism = hired, CancellationToken = ct }, worker =>
            {
                for (int task = worker; task < tasks && clock.Elapsed < time; task += hired)
                {
                    ct.ThrowIfCancellationRequested();
                    work(task, worker);
                }
            });
        }
        finally
        {
            free.Release(hired);
        }
    }

    // The first one that gets free in time, and whoever else has nothing to do. From the first on nothing breaks it off, or those who are
    // hired already would be lost.
    private int Hire(TimeSpan time, CancellationToken ct)
    {
        int hired = free.Wait(time > TimeSpan.Zero ? time : TimeSpan.Zero, ct) ? 1 : 0;

        while (hired > 0 && hired < Count && free.Wait(TimeSpan.Zero, CancellationToken.None))
        {
            hired++;
        }

        return hired;
    }
}
