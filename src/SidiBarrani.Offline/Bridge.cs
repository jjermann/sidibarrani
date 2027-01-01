using System;
using System.Collections.Generic;
using System.Runtime.InteropServices.JavaScript;
using System.Threading;
using System.Threading.Tasks;
using SidiBarrani.Rooms.Page;

namespace SidiBarrani.Offline;

/// <summary>
/// What the page can call, and what it is told. Partial, against the custom of this project, because the framework writes the other half.
/// </summary>
public static partial class Bridge
{
    private static readonly PageServer Server = new(TimeProvider.System, new PageLog(Fail));
    private static readonly Dictionary<int, CancellationTokenSource> Streams = [];

    /// <summary>Puts back the table that was kept last, and says whether that went well: an older version may have kept it.</summary>
    [JSExport]
    internal static bool Restore(string kept)
    {
        try
        {
            Server.Restore(kept);

            return true;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);

            return false;
        }
    }

    /// <summary>A request: three digits of status, then the answer.</summary>
    [JSExport]
    internal static string Send(string method, string path, string body)
    {
        (int status, string answer) = Server.Send(method, path, body);

        return $"{status}{answer}";
    }

    /// <summary>Opens a stream of screens under a number the page has chosen, unless there is no such table.</summary>
    [JSExport]
    internal static bool Open(int stream, string code)
    {
        if (!Server.Has(code))
        {
            return false;
        }

        CancellationTokenSource end = new();
        Streams[stream] = end;
        _ = Pass(stream, code, end.Token);

        return true;
    }

    [JSExport]
    internal static void Close(int stream)
    {
        if (Streams.Remove(stream, out CancellationTokenSource? end))
        {
            end.Cancel();
        }
    }

    [JSImport("show", "page")]
    private static partial void Show(int stream, string screen);

    [JSImport("keep", "page")]
    private static partial void Keep(string? room);

    [JSImport("fail", "page")]
    private static partial void Fail(string reason);

    private static async Task Pass(int stream, string code, CancellationToken ct)
    {
        string? kept = null;

        try
        {
            await foreach ((string screen, string? room) in Server.Watch(code, ct))
            {
                Show(stream, screen);

                // At a table that was left long ago, and to which one swipe back may lead, there is nothing to keep and nothing to forget.
                if (room != kept)
                {
                    Keep(room);
                    kept = room;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // The page has closed the stream.
        }
        catch (Exception exception)
        {
            Fail(exception.ToString());
        }
    }
}
