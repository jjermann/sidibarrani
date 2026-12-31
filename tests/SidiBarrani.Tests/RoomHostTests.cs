using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Rooms;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Server.Rooms;
using SidiBarrani.Server.Screens;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>What happens at a table by itself, with a clock that only moves when told to.</summary>
[TestClass]
public sealed class RoomHostTests
{
    private static readonly TimeSpan Moment = TimeSpan.FromMilliseconds(1);

    private static readonly RoomOptions Options = new()
    {
        AiPause = TimeSpan.FromSeconds(1),
        TrickPause = TimeSpan.FromSeconds(3),
        SidiPause = TimeSpan.FromSeconds(10),
        AwayAfter = TimeSpan.FromSeconds(5),
        EmptyRoomLife = TimeSpan.FromMinutes(30),
    };

    private FakeTimeProvider Time { get; } = new();

    private FakeLogger Log { get; } = new();

    [TestMethod]
    public async Task FullTrick_ClearedByHand_ShouldWaitForAHandAndThenGoOn()
    {
        // Arrange
        RoomHost host = HostOf(WithTrickOfAnAi());

        // Act
        await Pass(TimeSpan.FromHours(1));
        bool isPatient = host.Room.HasFullTrick;
        host.Execute(room => room.ClearTable(Friend, room.Game!.Moment));
        int before = host.Room.Game!.Moment;
        await Pass(Options.AiPause);

        // Assert
        isPatient.ShouldBeTrue();
        await Until(() => host.Room.Game.Moment > before, "the AI leads the next trick");
    }

    [TestMethod]
    public async Task FullTrick_NotClearedByHand_ShouldGoByItself()
    {
        // Arrange
        RoomHost host = HostOf(WithTrickOfAnAi().ChangePace(Me, new Pace { ClearByHand = false }));

        // Act
        await Pass(Options.TrickPause - Moment);
        bool isStillThere = host.Room.HasFullTrick;
        await Pass(Moment);

        // Assert
        isStillThere.ShouldBeTrue();
        await Until(() => !host.Room.HasFullTrick, "the table is cleared");
    }

    [TestMethod]
    public async Task Ai_WhenSomebodyElseComesAndGoes_ShouldNotThinkLonger()
    {
        // Arrange: Carla, an AI, is asked
        RoomHost host = HostOf(Running().After(Answer.Pass, Answer.Pass));
        int moment = host.Room.Game!.Round.Steps.Length;

        // Act
        await Pass(Options.AiPause / 2);
        host.Execute(room => room.SetPresence(Friend, isPresent: false));
        await Pass(Options.AiPause / 2);

        // Assert
        await Until(() => host.Room.Game.Round.Steps.Length > moment, "Carla has answered");
    }

    [TestMethod]
    [DataRow(Speed.Slow, 1.6)]
    [DataRow(Speed.Fast, 0.5)]
    public async Task Ai_AtAnotherSpeed_ShouldTakeItsTime(Speed speed, double factor)
    {
        // Arrange
        RoomHost host = HostOf(Running().After(Answer.Pass, Answer.Pass).ChangePace(Me, new Pace { Speed = speed }));

        // Act
        await Pass((Options.AiPause * factor) - Moment);
        bool isStillThinking = host.Room.Game!.Round.Steps.Length == 2;
        await Pass(Moment);

        // Assert
        isStillThinking.ShouldBeTrue();
        await Until(() => host.Room.Game.Round.Steps.Length > 2, "Carla has answered");
    }

    [TestMethod]
    public async Task Speed_ShouldCountForATrickButNotForTheTimeOfAPerson()
    {
        // Arrange
        Pace slow = new() { Speed = Speed.Slow, ClearByHand = false };
        RoomHost trick = HostOf(WithTrickOfAnAi().ChangePace(Me, slow));
        RoomHost question = HostOf(Running().After(Answer.Pass, Answer.Pass, Bid(60), Answer.Pass).ChangePace(Me, slow));

        // Act
        int? left = question.ScreenFor(Friend).Table!.MillisecondsLeft;
        await Pass(Options.TrickPause);

        // Assert
        left.ShouldBe(10_000);
        trick.Room.HasFullTrick.ShouldBeTrue("a slow table takes longer");
    }

    [TestMethod]
    public async Task Pace_WhenChangedWhileAnAiThinks_ShouldCountAtOnceAndLeadToOneAnswer()
    {
        // Arrange: Carla, an AI, is asked at a slow table
        RoomHost host = HostOf(Running().After(Answer.Pass, Answer.Pass).ChangePace(Me, new Pace { Speed = Speed.Slow }));

        // Act: the old pause would end 1.6 s after the start, the new one after 1.1 + 0.5 s, both at the same moment
        await Pass(TimeSpan.FromSeconds(1.1));
        host.Execute(room => room.ChangePace(Me, new Pace { Speed = Speed.Fast }));
        bool isStillThinking = host.Room.Game!.Round.Steps.Length == 2;
        await Pass(TimeSpan.FromSeconds(0.5));

        // Assert
        isStillThinking.ShouldBeTrue();
        await Until(() => host.Room.Game.Round.Steps.Length > 2, "Carla has answered");
        host.Room.Game.Round.Steps.Length.ShouldBe(3, "and only once");
        Log.Collector.Count.ShouldBe(0);
    }

    [TestMethod]
    public async Task StandIn_ForSomebodyWhoIsAway_ShouldAnswerInTheirPlace()
    {
        // Arrange: Beat is asked and has gone
        RoomHost host = HostOf(Running().After(Answer.Pass).SetPresence(Friend, isPresent: false));

        // Act
        host.Execute(room => room.StandIn(Me, Beat));
        await Pass(Options.AiPause);

        // Assert
        await Until(() => host.Room.Game!.Round.Steps.Length > 1, "an AI has answered for Beat");
    }

    [TestMethod]
    public async Task Table_ThatCannotGoOnByItself_ShouldSaySoInTheLog()
    {
        // Arrange: a pause no clock can keep
        RoomHost host = new(Table(), new RoomOptions { AiPause = TimeSpan.FromSeconds(-5), TrickPause = default, SidiPause = default, AwayAfter = default, EmptyRoomLife = default }, Time, Log, _ => { });

        // Act
        host.Execute(_ => Running().After(Answer.Pass, Answer.Pass));

        // Assert
        await Until(() => Log.Collector.Count > 0, "the error is in the log");
        Log.LatestRecord.Message.ShouldContain("ABC234");
    }

    [TestMethod]
    public async Task SidiQuestion_ToAPerson_ShouldSayHowLongItStaysAndThenCountAsNothing()
    {
        // Arrange: Carla has bid and Dario passed, so Beat is asked out of turn
        RoomHost host = HostOf(Running().After(Answer.Pass, Answer.Pass, Bid(60), Answer.Pass));

        // Act
        await Pass(TimeSpan.FromSeconds(4));
        int? left = host.ScreenFor(Friend).Table!.MillisecondsLeft;
        int? othersSee = host.ScreenFor(Me).Table!.MillisecondsLeft;
        await Pass(TimeSpan.FromSeconds(6));

        // Assert
        left.ShouldBe(6000);
        othersSee.ShouldBeNull();
        await Until(() => host.Room.Game!.Round.Asked == Anna, "silence counts as nothing, and Carla's partner is asked");
    }

    [TestMethod]
    public async Task Person_WhoReloadsThePage_ShouldNotCountAsAway()
    {
        // Arrange
        RoomHost host = HostOf(Running());
        using CancellationTokenSource page = new();
        await using IAsyncEnumerator<RoomScreen> screens = host.Watch(Friend, page.Token).GetAsyncEnumerator(page.Token);
        await screens.MoveNextAsync();

        // Act
        await page.CancelAsync();
        await screens.MoveNextAsync();
        await Pass(Options.AwayAfter - Moment);
        bool isStillThere = IsPresent(host, Beat);
        await Pass(Moment);

        // Assert
        isStillThere.ShouldBeTrue();
        await Until(() => !IsPresent(host, Beat), "Beat is away");
    }

    private static bool IsPresent(RoomHost host, Seat seat) => host.Room.HolderOf(seat) is PersonHolder { IsPresent: true };

    // Play goes on at random until an AI has won a full trick.
    private static Room WithTrickOfAnAi()
    {
        Room room = Running().AfterBidding().AfterCards(4);

        while (room.AiOf(room.Game!.Round.Asked) is null)
        {
            room = room.AfterCards(4);
        }

        return room;
    }

    private static async Task Until(Func<bool> condition, string what)
    {
        for (int i = 0; i < 500 && !condition(); i++)
        {
            await Task.Delay(10);
        }

        condition().ShouldBeTrue(what);
    }

    // The room is as it is from the first command on: only a change starts the clock.
    private RoomHost HostOf(Room room)
    {
        RoomHost host = new(Table(), Options, Time, Log, _ => { });
        host.Execute(_ => room);

        return host;
    }

    // An AI works its answer out on another thread, so real time has to pass as well.
    private async Task Pass(TimeSpan time)
    {
        await Task.Delay(30);
        Time.Advance(time);
        await Task.Delay(30);
    }
}
