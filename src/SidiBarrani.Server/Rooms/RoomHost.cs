using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rooms;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players;
using SidiBarrani.Server.Screens;

namespace SidiBarrani.Server.Rooms;

/// <summary>
/// Keeps one room in use: carries out one command after the other, deals, sends everybody their own view, and lets time
/// pass where the game needs it. Everything about the game itself is decided in <see cref="Room"/>.
/// </summary>
public sealed class RoomHost(Room room, RoomOptions options, TimeProvider time, ILogger logger, Action<RoomHost> changed) : IDisposable
{
    private readonly Lock gate = new();
    private readonly Broadcast<Guid, RoomScreen> screens = new();
    private readonly Dictionary<Guid, int> connections = [];
    private CancellationTokenSource waiting = new();
    private DateTimeOffset? goesOnAt;

    public Room Room { get; private set; } = room;

    public DateTimeOffset LastSeen { get; private set; } = time.GetUtcNow();

    private RoomOptions Options { get; } = options;

    private TimeProvider Time { get; } = time;

    private ILogger Logger { get; } = logger;

    private Action<RoomHost> Changed { get; } = changed;

    public void Execute(Func<Room, Room> command)
    {
        lock (gate)
        {
            Room before = Room;
            Room next = command(before);
            Room = next.NeedsDeal ? next.Deal(Shuffle(), new Seat(RandomNumberGenerator.GetInt32(Seat.Count))) : next;

            if (!WaitsForTheSame(before, Room))
            {
                waiting.Cancel();
                waiting = new CancellationTokenSource();
                goesOnAt = null;

                if (PauseIn(Room) is { } pause)
                {
                    goesOnAt = Time.GetUtcNow() + pause;
                    _ = GoOn(Room, pause, waiting.Token);
                }
            }

            screens.Send(ScreenFor);
        }

        Changed(this);
    }

    public RoomScreen ScreenFor(Guid person) => RoomScreenMapper.Map(RoomView.Of(Room, person), goesOnAt - Time.GetUtcNow());

    /// <summary>The screens of one person, from now on. While somebody listens, the person counts as present.</summary>
    public async IAsyncEnumerable<RoomScreen> Watch(Guid person, [EnumeratorCancellation] CancellationToken ct)
    {
        Connect(person, 1);

        try
        {
            await foreach (RoomScreen screen in screens.Listen(person, () => ScreenFor(person), ct))
            {
                yield return screen;
            }
        }
        finally
        {
            Connect(person, -1);
        }
    }

    public bool IsAbandoned() => connections.Count == 0 && Time.GetUtcNow() - LastSeen > Options.EmptyRoomLife;

    public void Dispose()
    {
        waiting.Cancel();
        waiting.Dispose();
    }

    private static Deal Shuffle()
    {
        Card[] pack = [.. CardSet.Full.ToList()];
        RandomNumberGenerator.Shuffle(pack.AsSpan());

        return Deal.FromPack(pack);
    }

    // Somebody who comes or goes does not make the table wait longer.
    private static bool WaitsForTheSame(Room before, Room after) =>
        ReferenceEquals(before.Game, after.Game)
        && before.HasFullTrick == after.HasFullTrick
        && before.Pace == after.Pace
        && AiToAnswer(before) == AiToAnswer(after);

    private static AiSettings? AiToAnswer(Room room) => room.Game is { Round.IsOver: false } game ? room.AiOf(game.Round.Asked) : null;

    // What happens by itself: a full trick is put away, an AI answers, and whoever stays silent has said nothing.
    private static Func<Room, Room> StepAfter(Room room)
    {
        if (room.HasFullTrick)
        {
            return current => current.Cleared();
        }

        Seat seat = room.Game!.Round.Asked;
        Answer answer = AiToAnswer(room) is { } ai ? AiPlayer.For(ai, Random.Shared).Decide(GameView.Of(room.Game, seat)) : Answer.Nothing;

        return current => current.AnswerFor(seat, answer);
    }

    private void Connect(Guid person, int change)
    {
        lock (gate)
        {
            int count = connections.GetValueOrDefault(person) + change;
            LastSeen = Time.GetUtcNow();

            if (count > 0)
            {
                connections[person] = count;
            }
            else
            {
                connections.Remove(person);
            }
        }

        _ = NotePresence(person, change > 0 ? TimeSpan.Zero : Options.AwayAfter);
    }

    // What counts is who is connected when the time is up, not who came or went.
    private async Task NotePresence(Guid person, TimeSpan delay)
    {
        await Task.Delay(delay, Time);
        Execute(current => current.SetPresence(person, connections.ContainsKey(person)));
    }

    // How long until the table goes on by itself, or null if it waits for a person.
    private TimeSpan? PauseIn(Room room)
    {
        double factor = room.Pace.Speed.Factor;

        return room switch
        {
            { HasFullTrick: true } => room.Pace.ClearByHand ? null : Options.TrickPause * factor,
            { Game: null or { Round.IsOver: true } } => null,
            _ when AiToAnswer(room) is not null => Options.AiPause * factor,
            { Game.Round.Question: Question.SidiOrNothing } => Options.SidiPause,
            _ => null,
        };
    }

    // Whatever changes what the table waits for first ends the waiting.
    private async Task GoOn(Room room, TimeSpan pause, CancellationToken ct)
    {
        try
        {
            Task delay = Task.Delay(pause, Time, ct);
            Func<Room, Room> step = await Task.Run(() => StepAfter(room), ct);
            await delay;
            Execute(current => ct.IsCancellationRequested ? throw new OperationCanceledException(ct) : step(current));
        }
        catch (OperationCanceledException)
        {
            // The table has gone on; the next waiting has already begun.
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "The table {Code} cannot go on by itself.", room.Code);
        }
    }
}
