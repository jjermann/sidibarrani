using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Players;

namespace SidiBarrani.Tests;

/// <summary>How the AIs of many tables share the processor.</summary>
[TestClass]
public sealed class WorkersTests
{
    private static readonly TimeSpan Enough = TimeSpan.FromSeconds(30);

    [TestMethod]
    public void Share_WhenOneAiThinksAlone_ShouldHaveAllWorkersAtTheSameTime()
    {
        // Arrange: nobody is done before all four have begun
        using CountdownEvent begun = new(4);
        bool[] haveMet = new bool[4];

        // Act
        new Workers(4).Share(tasks: 4, Enough, (task, _) =>
        {
            begun.Signal();
            haveMet[task] = begun.Wait(Enough);
        });

        // Assert
        haveMet.ShouldBe([true, true, true, true]);
    }

    [TestMethod]
    public void Share_WhenManyAisThink_ShouldNeverHaveMoreWorkersThanThereAre()
    {
        // Arrange
        Workers workers = new(2);
        ConcurrentQueue<int> atWork = [];
        int now = 0;
        Thread[] ais = [.. Enumerable.Range(0, 8).Select(_ => new Thread(() => workers.Share(tasks: 20, Enough, (_, _) =>
        {
            atWork.Enqueue(Interlocked.Increment(ref now));
            Thread.Sleep(1);
            Interlocked.Decrement(ref now);
        })))];

        // Act
        Array.ForEach(ais, ai => ai.Start());
        Array.ForEach(ais, ai => ai.Join());

        // Assert
        atWork.Max().ShouldBe(2);
        atWork.Count.ShouldBe(8 * 20, "and everything is done");
    }

    [TestMethod]
    public void Share_WhenNobodyGetsFreeInTime_ShouldGiveUp()
    {
        // Arrange
        Workers workers = new(1);
        int done = 0;

        // Act: the only worker is busy with the first task
        workers.Share(tasks: 1, Enough, (_, _) => workers.Share(tasks: 1, TimeSpan.FromMilliseconds(20), (_, _) => done++));
        int meanwhile = done;
        workers.Share(tasks: 1, Enough, (_, _) => done++);

        // Assert
        meanwhile.ShouldBe(0);
        done.ShouldBe(1, "afterwards the worker is free again");
    }

    [TestMethod]
    public void Share_WhenTimeIsOver_ShouldBeginNothingMore()
    {
        int done = 0;

        new Workers(1).Share(tasks: 100, TimeSpan.FromMilliseconds(20), (_, _) =>
        {
            Thread.Sleep(5);
            done++;
        });

        done.ShouldBeLessThan(100);
    }

    [TestMethod]
    public void Share_WhenNobodyNeedsTheResultAnyMore_ShouldStopAndLetTheWorkersGo()
    {
        // Arrange
        Workers workers = new(1);
        using CancellationTokenSource needed = new();
        int done = 0;

        // Act: the first task is also the last one that anybody needs
        Should.Throw<OperationCanceledException>(() => workers.Share(
            tasks: 100,
            Enough,
            (_, _) =>
            {
                done++;
                needed.Cancel();
            },
            needed.Token));
        int meanwhile = done;
        workers.Share(tasks: 1, Enough, (_, _) => done++);

        // Assert
        meanwhile.ShouldBe(1);
        done.ShouldBe(2, "the worker is free again");
    }
}
