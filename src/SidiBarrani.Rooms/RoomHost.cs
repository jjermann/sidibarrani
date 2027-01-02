using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players;
using SidiBarrani.Rooms.Screens;

namespace SidiBarrani.Rooms;

/// <summary>
/// Keeps one room in use: carries out one command after the other, deals, sends everybody their own view, and lets time
/// pass where the game needs it. Everything about the game itself is decided in <see cref="Room"/>.
/// </summary>
public sealed class RoomHost(Room room, RoomOptions options, TimeProvider time, ILogger logger, Action<Room, Room> changed) : IDisposable
{
    // So many times longer an AI waits while a person could still call out a Sidi before it speaks.
    private const double LongerForASidi = 2;

    // So much of its pause an AI may think. It answers at the end of it, so how long it has thought does not tell anything.
    private const double ShareToThink = 0.9;

    private readonly Lock gate = new();
    private readonly Broadcast<Guid, RoomScreen> screens = new();
    private readonly Dictionary<Guid, int> connections = [];
    private CancellationTokenSource waiting = new();
    private DateTimeOffset? goesOnAt;

    // When somebody who has a seat was here last. Whoever only waits for the next game does not count: no table is kept for them.
    private DateTimeOffset lastSeen = time.GetUtcNow();

    public Room Room { get; private set; } = room;

    private RoomOptions Options { get; } = options;

    private TimeProvider Time { get; } = time;

    private ILogger Logger { get; } = logger;

    private Action<Room, Room> Changed { get; } = changed;

    /// <summary>
    /// Carries out what a person wants. Whoever wants something is there, also if they were given up and it comes too late. Both are one
    /// change: somebody who was ready and wants to leave would otherwise be back for a moment, and the cards would be dealt.
    /// </summary>
    public void ExecuteFor(Guid person, Func<Room, Room> command)
    {
        try
        {
            Execute(room => command(room.SetPresence(person, isPresent: true)));
        }
        catch (RefusedException) when (Room.SeatOf(person) is { } seat && Room.HolderOf(seat) is { IsPresent: false })
        {
            Execute(room => room.SetPresence(person, isPresent: true));

            throw;
        }
    }

    public RoomScreen ScreenFor(Guid person) => RoomScreenMapper.Map(Room, person, goesOnAt - Time.GetUtcNow());

    private void Execute(Func<Room, Room> command, bool isTimeUp = false)
    {
        Room before;
        Room after;

        lock (gate)
        {
            before = Room;
            Room done = command(before);
            after = done.NeedsDeal ? done.Deal(Shuffle(), new Seat(RandomNumberGenerator.GetInt32(Seat.Count))) : done;
            Room = after;

            bool isNew = isTimeUp || !WaitsForTheSame(before, after);
            NextStep? next = isNew ? NextOf(after) : null;
            goesOnAt = isNew ? Time.GetUtcNow() + next?.Pause : goesOnAt;

            // First what has happened: where there is only one thread, in a page, an AI that begins to think would hold it back.
            screens.Send(ScreenFor);

            if (isNew)
            {
                waiting.Cancel();
                waiting = new CancellationTokenSource();
                _ = next is null ? Task.CompletedTask : GoOn(next, waiting.Token);
            }
        }

        Changed(before, after);
    }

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

    /// <summary>Whether nobody who has a seat has been here for long. It is asked every minute, and notes each time who is there.</summary>
    public bool IsAbandoned()
    {
        lock (gate)
        {
            DateTimeOffset now = Time.GetUtcNow();
            lastSeen = connections.Keys.Any(person => Room.SeatOf(person) is not null) ? now : lastSeen;

            return now - lastSeen > Options.EmptyRoomLife;
        }
    }

    public void Dispose()
    {
        waiting.Cancel();
        waiting.Dispose();
        screens.End();
    }

    private static Deal Shuffle()
    {
        Card[] pack = [.. CardSet.Full.ToList()];
        RandomNumberGenerator.Shuffle(pack.AsSpan());

        return Deal.FromPack(pack);
    }

    // Somebody who comes or goes does not make the table wait longer. Nor does a "nothing" that somebody has said without being asked:
    // nobody else is to learn of it, not even from an AI that suddenly answers sooner.
    private bool WaitsForTheSame(Room before, Room after) =>
        QuestionOf(before) == QuestionOf(after)
        && before.HasFullTrick == after.HasFullTrick
        && before.Pace.Speed == after.Pace.Speed
        && (!after.HasFullTrick || TrickStays(before) == TrickStays(after))
        && AiToAnswer(before) == AiToAnswer(after)
        && (before.KeepWaiting.Intersect(after.KeepWaiting).Any() || (before.KeepWaiting.Count == 0 && after.KeepWaiting.Count == 0));

    // The same seat is never asked the same twice in one moment.
    private static (int? Moment, Question? Question, Seat? Asked) QuestionOf(Room room) =>
        (room.Game?.Moment, room.Game?.Round.Question, room.Game?.Round.Asked);

    private static AiSettings? AiToAnswer(Room room) => room.Game is { Round.IsOver: false } game ? room.AiOf(game.Round.Asked) : null;

    // Somebody else may say "Sidi" or "nothing" to the newest bid before the one who is asked speaks. Everybody can see that, so an AI
    // that leaves them the time does not tell anything.
    private static bool CanCallOut(Room room) =>
        Seat.All.Any(seat => seat != room.Game!.Round.Asked
            && room.HolderOf(seat) is { IsPresent: true }
            && room.Game.Round.AllowedFor(seat).Contains(Answer.Nothing));

    private void Connect(Guid person, int change)
    {
        lock (gate)
        {
            int count = connections.GetValueOrDefault(person) + change;
            lastSeen = Room.SeatOf(person) is null ? lastSeen : Time.GetUtcNow();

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

    // What the table does by itself if nobody is faster, or null if there is nothing to wait for.
    private NextStep? NextOf(Room room)
    {
        double factor = room.Pace.Speed.Factor;

        if (room.HasFullTrick)
        {
            return TrickStays(room) is { } pause ? After(pause, current => current.Cleared()) : null;
        }

        if (AiToAnswer(room) is { } ai)
        {
            Seat seat = room.Game!.Round.Asked;
            TimeSpan pause = Options.AiPause * factor * (CanCallOut(room) ? LongerForASidi : 1);

            return new NextStep(pause, async ct =>
            {
                IPlayer player = AiPlayer.For(ai, room.Strangers, pause * ShareToThink, Random.Shared, ct);
                Answer answer = await AnswerOf(player, GameView.Of(room.Game, seat), ct);

                return current => current.AnswerFor(seat, answer);
            });
        }

        return room.Game is { Round: { Question: Question.SidiOrNothing, Asked: Seat silent } }
                ? After(Options.SidiPause, current => current.AnswerFor(silent, Answer.Nothing))
            : room.KeepWaiting is { Count: > 0 } waitedFor ? After(Options.Patience, current => current.GiveUp(waitedFor))
            : null;
    }

    private static NextStep After(TimeSpan pause, Func<Room, Room> step) => new(pause, _ => Task.FromResult(step));

    private static async Task<Answer> AnswerOf(IPlayer player, GameView view, CancellationToken ct)
    {
        Answer? answer = null;

        foreach (Answer? thought in player.Think(view))
        {
            answer = thought;

            // A page has only one thread: whoever waits for it comes first, a touch for instance, and may have made the thought needless.
            if (OperatingSystem.IsBrowser())
            {
                await Task.Yield();
                ct.ThrowIfCancellationRequested();
            }
        }

        return answer!.Value;
    }

    // How long a full trick lies there, or null if until somebody puts it away. The last one of a game does not wait for ever: somebody may
    // have sat down for the next game, and they do not see it.
    private TimeSpan? TrickStays(Room room) =>
        !room.Pace.ClearByHand ? Options.TrickPause * room.Pace.Speed.Factor
        : room.IsPlaying ? null
        : Options.Patience;

    // Whatever changes what the table waits for first ends the waiting.
    private async Task GoOn(NextStep next, CancellationToken ct)
    {
        try
        {
            Task delay = Task.Delay(next.Pause, Time, ct);

            // On a thread of its own: an AI may have to wait for its turn to think, and the commands must not miss a thread that waits.
            Func<Room, Room> step =
                await Task.Factory.StartNew(() => next.WorkOut(ct), ct, TaskCreationOptions.LongRunning, TaskScheduler.Default).Unwrap();
            await delay;
            Execute(current => ct.IsCancellationRequested ? throw new OperationCanceledException(ct) : step(current), isTimeUp: true);
        }
        catch (OperationCanceledException)
        {
            // The table has gone on; the next waiting has already begun.
        }
        catch (Exception exception)
        {
            Logger.LogError(exception, "The table {Code} cannot go on by itself.", Room.Code);
        }
    }

    /// <summary>
    /// What happens after a pause. Working it out can take a while, an AI has to think, so that happens during the pause.
    /// </summary>
    private sealed record NextStep(TimeSpan Pause, Func<CancellationToken, Task<Func<Room, Room>>> WorkOut);
}
