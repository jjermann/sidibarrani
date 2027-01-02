using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;

namespace SidiBarrani.Rooms;

/// <summary>
/// Hands every listener the newest value. Whoever is slow skips what is outdated: a value is always a whole picture. The
/// newest value is repeated from time to time, which keeps the connection open.
/// </summary>
public sealed class Broadcast<TKey, TValue>
    where TKey : notnull
    where TValue : class
{
    private static readonly TimeSpan RepeatAfter = TimeSpan.FromSeconds(20);
    private static readonly BoundedChannelOptions NewestOnly = new(1) { FullMode = BoundedChannelFullMode.DropOldest };

    private readonly Lock gate = new();
    private readonly List<(TKey Key, Channel<TValue> Channel)> listeners = [];

    public void Send(Func<TKey, TValue> valueFor)
    {
        lock (gate)
        {
            foreach ((TKey key, Channel<TValue> channel) in listeners)
            {
                channel.Writer.TryWrite(valueFor(key));
            }
        }
    }

    /// <summary>Nothing more will come: every listener still gets the newest value, and that was the last one.</summary>
    public void End()
    {
        lock (gate)
        {
            listeners.ForEach(listener => listener.Channel.Writer.TryComplete());
        }
    }

    public async IAsyncEnumerable<TValue> Listen(TKey key, Func<TValue> current, [EnumeratorCancellation] CancellationToken ct)
    {
        Channel<TValue> channel = Channel.CreateBounded<TValue>(NewestOnly);

        // Under the lock, or a change that is sent in between would be replaced by this older picture.
        lock (gate)
        {
            listeners.Add((key, channel));
            channel.Writer.TryWrite(current());
        }

        try
        {
            while (!ct.IsCancellationRequested && await NextOr(channel, current, ct) is { } next)
            {
                yield return next;
            }
        }
        finally
        {
            lock (gate)
            {
                listeners.Remove((key, channel));
            }
        }
    }

    private static async Task<TValue?> NextOr(Channel<TValue> channel, Func<TValue> current, CancellationToken ct)
    {
        using CancellationTokenSource patience = CancellationTokenSource.CreateLinkedTokenSource(ct);
        patience.CancelAfter(RepeatAfter);

        try
        {
            return await channel.Reader.ReadAsync(patience.Token);
        }
        catch (ChannelClosedException)
        {
            return null;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return current();
        }
    }
}
