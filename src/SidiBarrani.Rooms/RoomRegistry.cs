using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace SidiBarrani.Rooms;

/// <summary>The rooms in use, and the list of those that the start page shows.</summary>
public sealed class RoomRegistry(IOptions<RoomOptions> options, TimeProvider time, IDealer dealer, ILogger<RoomHost> logger)
    : BackgroundService
{
    // Without letters and digits that are easily confused: people read a code to each other.
    private const string CodeLetters = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";
    private const int CodeLength = 6;

    // Far more than friends need: it keeps a stranger from filling the memory with tables.
    private const int MostRooms = 200;
    private static readonly TimeSpan CleanUpInterval = TimeSpan.FromMinutes(1);

    private readonly ConcurrentDictionary<string, RoomHost> rooms = new();
    private readonly Broadcast<int, IReadOnlyList<RoomSummary>> lists = new();

    private RoomOptions Options { get; } = options.Value;

    private TimeProvider Time { get; } = time;

    private IDealer Dealer { get; } = dealer;

    private ILogger<RoomHost> Logger { get; } = logger;

    private RoundLog? Log { get; } = options.Value.KeptRounds is { } folder ? new RoundLog(folder, time) : null;

    /// <summary>Opens a new room, under a code of its own unless it already had one.</summary>
    public RoomHost Open(Guid person, string name, bool isShared, string? code = null)
    {
        if (rooms.Count >= MostRooms)
        {
            throw new RefusedException(Refusal.TooManyRooms);
        }

        while (true)
        {
            string itsCode = code ?? RandomNumberGenerator.GetString(CodeLetters, CodeLength);
            Room room = Room.Open(itsCode, person, name, isShared, Options.ListsNewRooms);
            RoomHost host = new(room, Options, Time, Dealer, Logger, OnChange);

            if (rooms.TryAdd(room.Code, host))
            {
                return host;
            }

            if (code is not null)
            {
                throw new ArgumentException($"There is a table {code} already.", nameof(code));
            }
        }
    }

    public RoomHost Find(string code) =>
        rooms.TryGetValue(code.ToUpperInvariant(), out RoomHost? host) ? host : throw new RefusedException(Refusal.RoomNotFound);

    /// <summary>Rooms with a free seat where somebody is, those without a running game first.</summary>
    public IReadOnlyList<RoomSummary> List() =>
        [.. rooms.Values
            .Select(host => host.Room)
            .Where(room => room.IsListed && room.Holders.Any(holder => holder is { IsPresent: true }) && room.Holders.Contains(null))
            .Select(RoomSummary.Of)
            .OrderBy(room => room.IsPlaying)
            .ThenBy(room => room.Code, StringComparer.Ordinal)];

    public IAsyncEnumerable<IReadOnlyList<RoomSummary>> WatchList(CancellationToken ct) => lists.Listen(0, List, ct);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using PeriodicTimer timer = new(CleanUpInterval, Time);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            foreach (RoomHost host in rooms.Values.Where(host => host.IsAbandoned()))
            {
                Close(host.Room.Code);
            }

            lists.Send(_ => List());
        }
    }

    private void OnChange(Room before, Room after)
    {
        Log?.Note(before, after);

        if (before.IsListed || after.IsListed)
        {
            lists.Send(_ => List());
        }

        if (after.IsDeserted)
        {
            Close(after.Code);
        }
    }

    private void Close(string code)
    {
        if (rooms.TryRemove(code, out RoomHost? host))
        {
            host.Dispose();
        }
    }
}
