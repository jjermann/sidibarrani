using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Rooms;
using SidiBarrani.Rooms.Screens;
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
        Patience = TimeSpan.FromMinutes(1),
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
        host.ExecuteFor(Me, room => room.ClearTable(Friend, room.Game!.Moment));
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
    public async Task FullTrick_WhenEverybodyIsAway_ShouldWaitForThem()
    {
        // Arrange
        RoomHost host = HostOf(WithTrickOfAnAi());

        // Act
        host.ExecuteFor(Me, room => room.SetPresence(Me, isPresent: false).SetPresence(Friend, isPresent: false));
        await Pass(Options.TrickPause * 10);

        // Assert
        host.Room.HasFullTrick.ShouldBeTrue();
    }

    [TestMethod]
    public async Task FullTrick_AtTheEndOfAGame_ShouldNotKeepSomebodyWaitingWhoSitsDownForTheNextOne()
    {
        // Arrange: Anna and Beat look connected, but nobody puts the last trick away, and Eva does not see it
        Guid eva = Guid.NewGuid();
        RoomHost host = HostOf(Running(rules: RuleSet.House with { Target = 100 }).AfterBidding().AfterCards(36));
        host.ExecuteFor(eva, room => room.Sit(eva, "Eva", Carla).Ready(eva));

        // Act
        await Pass(Options.Patience - Moment);
        bool isStillThere = host.Room.HasFullTrick;
        await Pass(Moment);
        await Until(() => !host.Room.HasFullTrick, "it has gone by itself");
        await Pass(Options.Patience);

        // Assert
        isStillThere.ShouldBeTrue("somebody could still look at it");
        await Until(() => !IsPresent(host, Anna) && !IsPresent(host, Beat), "now Eva can take them off and begin");
    }

    [TestMethod]
    public async Task Ai_WhenSomebodyElseComesAndGoes_ShouldNotThinkLonger()
    {
        // Arrange: Carla, an AI, is asked
        RoomHost host = HostOf(Running().After(Answer.Pass, Answer.Pass));
        int moment = host.Room.Game!.Round.Steps.Length;

        // Act
        await Pass(Options.AiPause / 2);
        host.ExecuteFor(Me, room => room.SetPresence(Friend, isPresent: false));
        await Pass(Options.AiPause / 2);

        // Assert
        await Until(() => host.Room.Game.Round.Steps.Length > moment, "Carla has answered");
    }

    [TestMethod]
    public async Task Ai_WhenTheTableBeginsToCountAlong_ShouldNotThinkLonger()
    {
        // Arrange: Carla, an AI, is asked
        RoomHost host = HostOf(Running().After(Answer.Pass, Answer.Pass));

        // Act
        await Pass(Options.AiPause / 2);
        host.ExecuteFor(Me, room => room.ChangePace(Me, room.Pace with { CountAlong = true }));
        await Pass(Options.AiPause / 2);

        // Assert
        await Until(() => host.Room.Game!.Round.Steps.Length > 2, "Carla has answered");
    }

    [TestMethod]
    public async Task Ai_WhenTheLastPersonLeavesWhileItThinks_ShouldNotAnswerAnyMore()
    {
        // Arrange: Carla, an AI, is asked
        RoomHost host = HostOf(Running().After(Answer.Pass, Answer.Pass));
        host.ExecuteFor(Friend, room => room.Leave(Friend));

        // Act
        host.ExecuteFor(Me, room => room.Leave(Me));
        await Pass(Options.AiPause);

        // Assert
        host.Room.Game.ShouldBeNull("nobody plays it any more");
        Log.Collector.Count.ShouldBe(0);
    }

    [TestMethod]
    public void Cards_OnceEverybodyIsReady_ShouldBeThoseOfTheDealer()
    {
        // Arrange
        KnownDealer dealer = new() { Cards = SomeDeal(seed: 7), First = Carla };
        RoomHost host = HostOf(Table().Ready(Me), dealer);

        // Act
        host.ExecuteFor(Friend, room => room.Ready(Friend));

        // Assert
        Round round = host.Room.Game!.Round;
        (round.Deal, round.Opener).ShouldBe((dealer.Cards, Carla));
    }

    [TestMethod]
    public async Task Ai_WhenItIsAsked_ShouldGiveTheAnswerOfItsPlayer()
    {
        // Arrange: Anna and Beat have passed, and Carla is an AI that bids
        KnownDealer dealer = new() { Plays = (_, _) => Bid(90) };
        RoomHost host = HostOf(Running().After(Answer.Pass, Answer.Pass), dealer);

        // Act
        await Pass(Options.AiPause);

        // Assert
        await Until(() => host.Room.Game!.Round.Steps.Length > 2, "Carla has answered");
        host.Room.Game!.Round.Steps[2].ShouldBe(new Step(Carla, Bid(90)));
    }

    [TestMethod]
    public async Task Ai_WhenTheTableGoesOnWithoutIt_ShouldStopThinking()
    {
        // Arrange: Carla, an AI, thinks for as long as somebody needs her answer
        int begun = 0;
        int stopped = 0;
        KnownDealer dealer = new()
        {
            Plays = (_, ct) =>
            {
                Interlocked.Increment(ref begun);
                ct.WaitHandle.WaitOne();
                Interlocked.Increment(ref stopped);

                throw new OperationCanceledException(ct);
            },
        };
        using RoomHost host = HostOf(Running().After(Answer.Pass, Answer.Pass), dealer);
        await Until(() => begun == 1, "Carla thinks");

        // Act
        host.ExecuteFor(Me, room => room.ChangePace(Me, new Pace { Speed = Speed.Fast }));

        // Assert
        await Until(() => stopped == 1, "nobody needs the first answer any more");
        Log.Collector.GetSnapshot().ShouldBeEmpty("that is no mistake");
    }

    [TestMethod]
    public async Task Ai_WhenItIsAsked_ShouldHaveAThreadOfItsOwnToWaitOn()
    {
        // Arrange: a trace follows all that begins here, onto whatever thread it goes
        int here = Environment.CurrentManagedThreadId;
        bool hasOwnThread = false;
        AsyncLocal<string> trace = new(_ =>
        {
            if (Environment.CurrentManagedThreadId != here && !Thread.CurrentThread.IsThreadPoolThread)
            {
                hasOwnThread = true;
            }
        });
        trace.Value = "Carla thinks";

        // Act
        HostOf(Running().After(Answer.Pass, Answer.Pass));

        // Assert
        await Until(() => hasOwnThread, "those of the server are for the commands");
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
        host.ExecuteFor(Me, room => room.ChangePace(Me, new Pace { Speed = Speed.Fast }));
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
        host.ExecuteFor(Me, room => room.StandIn(Me, Beat));
        await Pass(Options.AiPause);

        // Assert
        await Until(() => host.Room.Game!.Round.Steps.Length > 1, "an AI has answered for Beat");
    }

    [TestMethod]
    public async Task Table_ThatCannotGoOnByItself_ShouldSaySoInTheLog()
    {
        // Arrange: a pause no clock can keep
        RoomHost host = new(
            Table(),
            new RoomOptions
            {
                AiPause = TimeSpan.FromSeconds(-5),
                TrickPause = default,
                SidiPause = default,
                Patience = default,
                AwayAfter = default,
                EmptyRoomLife = default
            },
            Time,
            new KnownDealer(),
            Log,
            (_, _) => { });

        // Act
        host.ExecuteFor(Me, _ => Running().After(Answer.Pass, Answer.Pass));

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
        othersSee.ShouldBe(6000, "they wait as well");
        await Until(() => host.Room.Game!.Round.Asked == Anna, "silence counts as nothing, and Carla's partner is asked");
    }

    [TestMethod]
    public async Task Ai_WhileAPersonCouldStillCallASidi_ShouldLeaveThemMoreTime()
    {
        // Arrange: Anna bids, Beat is an AI now and is asked, and Dario, a person now, may call out a Sidi
        Guid dario = Guid.NewGuid();
        RoomHost host = HostOf(WithTwoAisOnTheRight(dario).After(Bid(60)));

        // Act
        await Pass(Options.AiPause);
        int afterTheUsualPause = host.Room.Game!.Round.Steps.Length;
        await Pass(Options.AiPause);

        // Assert
        afterTheUsualPause.ShouldBe(1);
        await Until(() => host.Room.Game.Round.Steps.Length > 1, "Beat has answered");
    }

    [TestMethod]
    public async Task Ai_WhenSomebodySaysNothingEarly_ShouldNotAnswerSoonerThanOtherwise()
    {
        // Arrange: as above, and Dario says that he does not want to
        Guid dario = Guid.NewGuid();
        RoomHost host = HostOf(WithTwoAisOnTheRight(dario).After(Bid(60)));
        await Pass(Options.AiPause / 5);
        host.ExecuteFor(dario, room => room.Answer(dario, Answer.Nothing, room.Game!.Moment));

        // Act
        await Pass(Options.AiPause * 1.5);
        bool isStillThinking = host.Room.Game!.Round.Asked == Beat;
        await Pass(Options.AiPause * 0.3);

        // Assert
        isStillThinking.ShouldBeTrue("or everybody would learn that Dario has said something");
        await Until(() => host.Room.Game.Round.Asked != Beat, "Beat has answered");
    }

    [TestMethod]
    public async Task Ai_WhenThePersonWhoCouldCallASidiIsAway_ShouldNotWaitForThem()
    {
        // Arrange
        Guid dario = Guid.NewGuid();
        RoomHost host = HostOf(WithTwoAisOnTheRight(dario).SetPresence(dario, isPresent: false).After(Bid(60)));

        // Act
        await Pass(Options.AiPause);

        // Assert
        await Until(() => host.Room.Game!.Round.Asked != Beat, "Beat has answered");
    }

    [TestMethod]
    public async Task Person_WhoIsNotReady_ShouldNotKeepTheOthersFromTheNextRoundForEver()
    {
        // Arrange: Anna wants to go on, Beat's phone is frozen
        RoomHost host = HostOf(Running().AfterBidding().AfterCards(36).Cleared());
        host.ExecuteFor(Me, room => room.Ready(Me));

        // Act
        await Pass(Options.Patience);

        // Assert
        await Until(() => host.Room.Game!.Finished.Count == 1, "the next round is dealt");
    }

    [TestMethod]
    public async Task Patience_WhenSomebodyElseComesAndGoes_ShouldNotBeginAgain()
    {
        // Arrange: two frozen phones, of which one loses the line for a moment
        Guid dario = Guid.NewGuid();
        Room table = Table().Sit(dario, "Dario", Dario).Ready(Me);
        RoomHost host = HostOf(table);
        await Pass(Options.Patience / 2);
        host.ExecuteFor(Me, room => room.SetPresence(Friend, isPresent: false));

        // Act
        await Pass(Options.Patience / 2);

        // Assert
        await Until(() => !IsPresent(host, Dario), "Dario is away");
    }

    [TestMethod]
    public async Task Person_WhoHasJustSatDown_ShouldHaveAMinuteOfTheirOwn()
    {
        // Arrange: Beat wants to begin, and Anna's phone is frozen
        Guid eva = Guid.NewGuid();
        RoomHost host = HostOf(Table().Ready(Friend));
        await Pass(Options.Patience * 0.9);
        host.ExecuteFor(eva, room => room.Sit(eva, "Eva", Carla));

        // Act
        await Pass(Options.Patience * 0.1);
        await Until(() => !IsPresent(host, Anna), "Anna is away");
        bool isEvaThere = IsPresent(host, Carla);
        await Pass(Options.Patience);

        // Assert
        isEvaThere.ShouldBeTrue("she has only just come");
        await Until(() => !IsPresent(host, Carla), "then she has had her minute too");
    }

    [TestMethod]
    public void Person_WhoLeavesWhileTheyAreAway_ShouldNotHaveTheCardsDealtByThat()
    {
        // Arrange: Anna was ready and is on the start page; Beat is ready and waits for her
        RoomHost host = HostOf(Table().Ready(Me).SetPresence(Me, isPresent: false).Ready(Friend));

        // Act
        host.ExecuteFor(Me, room => room.Leave(Me));

        // Assert
        host.Room.Game.ShouldBeNull("Beat has not agreed to play with one more AI");
        host.Room.Ready.ShouldBeEmpty();
    }

    [TestMethod]
    public async Task Person_WhoPlaysAlone_ShouldHaveAllTheTimeInTheWorld()
    {
        RoomHost host = HostOf(Alone().Ready(Me).Deal(SomeDeal(), Anna));

        await Pass(Options.Patience * 10);

        IsPresent(host, Anna).ShouldBeTrue();
    }

    [TestMethod]
    public void Command_ThatIsRefused_ShouldStillShowThatItsPersonIsThere()
    {
        // Arrange: an AI plays for Anna, and she answers just too late
        RoomHost host = HostOf(Running());
        host.ExecuteFor(Friend, room => room.GiveUp(Seat.All).StandIn(Friend, Anna));

        // Act
        Should.Throw<RefusedException>(() => host.ExecuteFor(Me, room => room.Answer(Me, Answer.Pass, moment: 99)));

        // Assert
        IsPresent(host, Anna).ShouldBeTrue();
        host.Room.AiOf(Anna).ShouldBeNull();
    }

    [TestMethod]
    public async Task Person_WhoDoesNotAnswer_ShouldCountAsAwayUntilTheyDoSomething()
    {
        // Arrange: Anna is asked, and her phone still looks connected
        RoomHost host = HostOf(Running());

        // Act
        await Pass(Options.Patience - Moment);
        bool isStillThere = IsPresent(host, Anna);
        await Pass(Moment);

        // Assert
        isStillThere.ShouldBeTrue();
        await Until(() => !IsPresent(host, Anna), "Anna is away");
        host.ExecuteFor(Me, room => room.Answer(Me, Answer.Pass, room.Game!.Moment));
        IsPresent(host, Anna).ShouldBeTrue();
        host.Room.Game!.Round.Asked.ShouldBe(Beat);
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

    [TestMethod]
    public async Task Table_ShouldBeKeptForThoseWhoHaveASeatAndNotForSomebodyWhoOnlyWaits()
    {
        // Arrange: at one table Anna has never closed the page, at the next one a visitor
        RoomHost played = HostOf(Running());
        RoomHost deserted = HostOf(Running());
        await using IAsyncEnumerator<RoomScreen> ofAnna = played.Watch(Me, CancellationToken.None).GetAsyncEnumerator();
        await using IAsyncEnumerator<RoomScreen> ofAVisitor = deserted.Watch(Guid.NewGuid(), CancellationToken.None).GetAsyncEnumerator();
        await ofAnna.MoveNextAsync();
        await ofAVisitor.MoveNextAsync();

        // Act
        Time.Advance(Options.EmptyRoomLife + Moment);

        // Assert
        played.IsAbandoned().ShouldBeFalse();
        deserted.IsAbandoned().ShouldBeTrue();
    }

    [TestMethod]
    public async Task Table_WhenSomebodyWhoHasASeatOnlyLooksIn_ShouldBeKeptAsLongAgain()
    {
        // Arrange
        RoomHost host = HostOf(Running());
        using CancellationTokenSource page = new();
        await using IAsyncEnumerator<RoomScreen> screens = host.Watch(Friend, page.Token).GetAsyncEnumerator(page.Token);

        // Act
        Time.Advance(Options.EmptyRoomLife - Moment);
        await screens.MoveNextAsync();
        await page.CancelAsync();
        await screens.MoveNextAsync();
        Time.Advance(Options.EmptyRoomLife);
        bool isKept = !host.IsAbandoned();
        Time.Advance(Moment);

        // Assert
        isKept.ShouldBeTrue();
        host.IsAbandoned().ShouldBeTrue();
    }

    [TestMethod]
    [Timeout(5_000)]
    public async Task Screens_OfATableThatIsGone_ShouldEndAfterTheLastOne()
    {
        // Arrange
        RoomHost host = HostOf(Running());
        await using IAsyncEnumerator<RoomScreen> screens = host.Watch(Me, CancellationToken.None).GetAsyncEnumerator();
        await screens.MoveNextAsync();

        // Act
        host.ExecuteFor(Me, room => room.Leave(Me));
        host.Dispose();

        // Assert
        (await screens.MoveNextAsync()).ShouldBeTrue();
        screens.Current.IsSeated.ShouldBeFalse("whoever leaves still sees that they have");
        (await screens.MoveNextAsync()).ShouldBeFalse("or somebody would wait at a table that is no longer there");
    }

    // Anna and Dario are people, Beat and Carla AIs.
    private static Room WithTwoAisOnTheRight(Guid dario) => Table()
        .Leave(Friend)
        .Sit(dario, "Dario", Dario)
        .Ready(Me)
        .Ready(dario)
        .Deal(SomeDeal(), Anna);

    private static bool IsPresent(RoomHost host, Seat seat) => host.Room.HolderOf(seat) is { IsPresent: true };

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
    private RoomHost HostOf(Room room, KnownDealer? dealer = null)
    {
        RoomHost host = new(Table(), Options, Time, dealer ?? new KnownDealer(), Log, (_, _) => { });
        host.ExecuteFor(Me, _ => room);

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
