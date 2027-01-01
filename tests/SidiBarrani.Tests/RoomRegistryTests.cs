using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Server.Rooms;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>What the lobby shows.</summary>
[TestClass]
public sealed class RoomRegistryTests
{
    // The newest list is repeated after twenty seconds: whoever waits longer than this does not learn of a change at once.
    private static readonly TimeSpan AtOnce = TimeSpan.FromSeconds(5);

    [TestMethod]
    public async Task Lobby_WhenATableIsHidden_ShouldNoLongerShowIt()
    {
        // Arrange
        RoomOptions options = new()
        {
            AiPause = default,
            TrickPause = default,
            SidiPause = default,
            Patience = TimeSpan.FromMinutes(1),
            AwayAfter = TimeSpan.FromSeconds(5),
            EmptyRoomLife = TimeSpan.FromMinutes(30),
        };
        using RoomRegistry registry = new(Options.Create(options), new FakeTimeProvider(), NullLogger<RoomHost>.Instance);
        RoomHost host = registry.Open(isListed: true);
        host.ExecuteFor(Me, room => room.Sit(Me, "Anna", Anna));
        await using IAsyncEnumerator<IReadOnlyList<RoomSummary>> lobby = registry.WatchList(CancellationToken.None).GetAsyncEnumerator();
        await lobby.MoveNextAsync();
        int before = lobby.Current.Count;

        // Act
        host.ExecuteFor(Me, room => room.ChangeListing(Me, isListed: false));
        await lobby.MoveNextAsync().AsTask().WaitAsync(AtOnce);

        // Assert
        before.ShouldBe(1);
        lobby.Current.ShouldBeEmpty();
    }
}
