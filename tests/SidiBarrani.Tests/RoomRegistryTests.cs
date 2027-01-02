using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Rooms;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>Which tables there are, and what the start page shows of them.</summary>
[TestClass]
public sealed class RoomRegistryTests
{
    // The newest list is repeated after twenty seconds: whoever waits longer than this does not learn of a change at once.
    private static readonly TimeSpan AtOnce = TimeSpan.FromSeconds(5);

    private FakeTimeProvider Time { get; } = new();

    [TestMethod]
    [Timeout(5_000)]
    public void Open_WithACodeThatIsTaken_ShouldBeRefused()
    {
        using RoomRegistry registry = RegistryOf(listsNewRooms: false);
        RoomHost first = registry.Open(Me, "", isShared: false, "ABC234");

        Should.Throw<ArgumentException>(() => registry.Open(Me, "", isShared: false, "ABC234"));

        registry.Find("ABC234").ShouldBe(first);
    }

    [TestMethod]
    public async Task StartPage_WhenATableIsHidden_ShouldNoLongerShowIt()
    {
        // Arrange
        using RoomRegistry registry = RegistryOf(listsNewRooms: true);
        RoomHost host = registry.Open(Me, "Anna", isShared: true);
        await using IAsyncEnumerator<IReadOnlyList<RoomSummary>> lists = registry.WatchList(CancellationToken.None).GetAsyncEnumerator();
        await lists.MoveNextAsync();
        int before = lists.Current.Count;

        // Act
        host.ExecuteFor(Me, room => room.ChangeListing(Me, isListed: false));
        await lists.MoveNextAsync().AsTask().WaitAsync(AtOnce);

        // Assert
        before.ShouldBe(1);
        lists.Current.ShouldBeEmpty();
    }

    [TestMethod]
    public void StartPage_ShouldOnlyShowATableOnceSomebodyWantsThatUnlessTheServerIsAtHome()
    {
        // Arrange
        using RoomRegistry open = RegistryOf(listsNewRooms: false);
        using RoomRegistry home = RegistryOf(listsNewRooms: true);

        // Act
        RoomHost host = open.Open(Me, "Anna", isShared: true);
        bool isHidden = open.List().Count == 0;
        host.ExecuteFor(Me, room => room.ChangeListing(Me, isListed: true));
        home.Open(Me, "Anna", isShared: true);
        home.Open(Friend, "", isShared: false);

        // Assert
        isHidden.ShouldBeTrue();
        open.List().ShouldHaveSingleItem().Names.ShouldBe(["Anna"]);
        home.List().ShouldHaveSingleItem().Names.ShouldBe(["Anna"], "a table alone is never shown");
    }

    [TestMethod]
    public void StartPage_ShouldShowATableAsLongAsItHasAFreeSeatAndSayWhetherAGameIsRunning()
    {
        // Arrange
        using RoomRegistry registry = RegistryOf(listsNewRooms: true);
        RoomHost host = registry.Open(Me, "Anna", isShared: true);

        // Act
        host.ExecuteFor(Me, _ => Running());
        RoomSummary playing = registry.List().ShouldHaveSingleItem();
        host.ExecuteFor(Me, _ => Table().Sit(Guid.NewGuid(), "Carla", Carla).Sit(Guid.NewGuid(), "Dario", Dario));

        // Assert
        (playing.FreeSeats, playing.IsPlaying).ShouldBe((2, true));
        registry.List().ShouldBeEmpty("every seat is taken");
    }

    [TestMethod]
    public void TableAlone_ShouldBeGoneWithItsPersonButNotOneThatOthersCanComeTo()
    {
        // Arrange
        using RoomRegistry registry = RegistryOf(listsNewRooms: false);
        RoomHost alone = registry.Open(Me, "", isShared: false);
        RoomHost shared = registry.Open(Me, "Anna", isShared: true);

        // Act
        alone.ExecuteFor(Me, room => room.Ready(Me));
        bool isThereWhilePlaying = registry.Find(alone.Room.Code) == alone;
        alone.ExecuteFor(Me, room => room.Leave(Me));
        shared.ExecuteFor(Me, room => room.Leave(Me));

        // Assert
        isThereWhilePlaying.ShouldBeTrue();
        Should.Throw<RefusedException>(() => registry.Find(alone.Room.Code)).Refusal.ShouldBe(Refusal.RoomNotFound);
        registry.Find(shared.Room.Code).ShouldBe(shared);
    }

    [TestMethod]
    public async Task Open_WhenThereAreTooManyTables_ShouldRefuseUntilEmptyOnesAreGone()
    {
        // Arrange
        using RoomRegistry registry = RegistryOf(listsNewRooms: false);
        await registry.StartAsync(CancellationToken.None);

        // Act
        int opened = Enumerable.Range(0, 300).Count(_ => Opening(registry) is null);
        Refusal? refusal = Opening(registry);

        for (int minutes = 0; minutes < 60 && Opening(registry) is not null; minutes++)
        {
            Time.Advance(TimeSpan.FromMinutes(1));

            // Empty tables are put away on another thread.
            await Task.Delay(10);
        }

        // Assert
        opened.ShouldBe(200);
        refusal.ShouldBe(Refusal.TooManyRooms);
        Opening(registry).ShouldBeNull();
    }

    // Why no further table can be opened, or null if it was.
    private static Refusal? Opening(RoomRegistry registry)
    {
        try
        {
            registry.Open(Guid.NewGuid(), "", isShared: false);

            return null;
        }
        catch (RefusedException refused)
        {
            return refused.Refusal;
        }
    }

    private RoomRegistry RegistryOf(bool listsNewRooms)
    {
        RoomOptions options = new()
        {
            AiPause = default,
            TrickPause = default,
            SidiPause = default,
            Patience = TimeSpan.FromMinutes(1),
            AwayAfter = TimeSpan.FromSeconds(5),
            EmptyRoomLife = TimeSpan.FromMinutes(30),
            ListsNewRooms = listsNewRooms,
        };

        return new RoomRegistry(Options.Create(options), Time, new Dealer(), NullLogger<RoomHost>.Instance);
    }
}
