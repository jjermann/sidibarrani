using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Rooms;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

[TestClass]
public sealed class RoomTests
{
    [TestMethod]
    public void Room_ShouldDealOnlyWhenEveryPersonIsReady()
    {
        Table().GetReady(Me, isReady: true).NeedsDeal.ShouldBeFalse();
        Table().GetReady(Me, isReady: true).GetReady(Friend, isReady: true).NeedsDeal.ShouldBeTrue();
    }

    [TestMethod]
    public void Room_BeforeTheFirstRound_ShouldWaitForSomebodyWhoIsAway() =>
        Table().SetPresence(Friend, isPresent: false).GetReady(Me, isReady: true).NeedsDeal.ShouldBeFalse();

    [TestMethod]
    public void Ready_InTheMiddleOfARound_ShouldBeRefused() =>
        Should.Throw<RefusedException>(() => Running().GetReady(Me, isReady: true)).Refusal.ShouldBe(Refusal.NotAllowedNow);

    [TestMethod]
    public void Rules_ThatContradictEachOther_ShouldBeRefused() =>
        Should.Throw<RefusedException>(() => Table().Agree(Me, RuleSet.House with { BidStep = 5 })).Refusal.ShouldBe(Refusal.SettingNotPossible);

    [TestMethod]
    public void Seat_OfSomebodyWhoIsThere_ShouldNotBeCleared() =>
        Should.Throw<RefusedException>(() => Table().Clear(Me, Beat)).Refusal.ShouldBe(Refusal.SeatTaken);

    [TestMethod]
    public void Seat_LeftInARunningGame_ShouldBeTakenOverByAnAi()
    {
        // Act
        Room room = Running().Leave(Friend);

        // Assert
        room.AiOf(Beat).ShouldNotBeNull();
        room.IsPlaying.ShouldBeTrue();
        Table().Leave(Friend).HolderOf(Beat).ShouldBeNull("before a game it is free again");
    }

    [TestMethod]
    public void Table_ShouldNotBeClearedByAVisitor()
    {
        Room full = Running().AfterBidding().AfterCards(4);

        Should.Throw<RefusedException>(() => full.ClearTable(Guid.NewGuid(), full.Game!.Moment)).Refusal.ShouldBe(Refusal.NoSeat);
    }

    [TestMethod]
    public void Rules_WhenChanged_ShouldTakeBackEverybodysReady() =>
        Table().GetReady(Friend, isReady: true).Agree(Me, RuleSet.Published).Ready.ShouldBeEmpty();

    [TestMethod]
    public void Rules_WhileTheGameRuns_ShouldNotChange() =>
        Should.Throw<RefusedException>(() => Running().Agree(Me, RuleSet.Published)).Refusal.ShouldBe(Refusal.GameIsRunning);

    [TestMethod]
    public void Sidi_MeantForABidThatIsNoLongerTheHighest_ShouldBeRefused()
    {
        // Arrange
        Room room = Running().AnswerFor(Anna, Bid(50));
        int seen = room.Game!.Moment;

        // Act
        Room raised = room.AnswerFor(Beat, Answer.Pass).AnswerFor(Dario, Answer.Nothing).AnswerFor(Carla, Bid(60));

        // Assert
        Should.Throw<RefusedException>(() => raised.Answer(Friend, Answer.Sidi, seen)).Refusal.ShouldBe(Refusal.TooLate);
    }

    [TestMethod]
    public void StandIn_ForSomebodyWhoIsAway_ShouldEndWhenTheyAreBack()
    {
        // Act
        Room room = Running().SetPresence(Friend, isPresent: false).StandIn(Me, Beat);

        // Assert
        room.AiOf(Beat).ShouldNotBeNull();
        room.SetPresence(Friend, isPresent: true).AiOf(Beat).ShouldBeNull();
        Should.Throw<RefusedException>(() => Running().StandIn(Me, Beat)).Refusal.ShouldBe(Refusal.NotAllowedNow);
    }

    [TestMethod]
    public void Seat_OfAnAiInARunningGame_ShouldBeClosedToEverybody() =>
        Should.Throw<RefusedException>(() => Running().Sit(Guid.NewGuid(), "Eva", Carla)).Refusal.ShouldBe(Refusal.GameIsRunning);

    [TestMethod]
    public void Trick_WhenFull_ShouldLieThereUntilSomebodyPutsItAway()
    {
        // Arrange
        Room room = Running().AfterBidding().AfterCards(4);
        int moment = room.Game!.Moment;

        // Act
        Room cleared = room.ClearTable(Friend, moment);

        // Assert
        Running().AfterBidding().AfterCards(3).HasFullTrick.ShouldBeFalse();
        room.HasFullTrick.ShouldBeTrue();
        cleared.HasFullTrick.ShouldBeFalse();
        cleared.ClearTable(Me, moment).HasFullTrick.ShouldBeFalse("a second hand is not refused, only too late");
    }

    [TestMethod]
    public void Trick_WhenTheNextCardIsPlayed_ShouldBeGone()
    {
        // Arrange
        Room full = Running().AfterBidding().AfterCards(4);

        // Act
        Room next = full.AfterCards(1);

        // Assert
        next.HasFullTrick.ShouldBeFalse();
        next.AfterCards(3).HasFullTrick.ShouldBeTrue("having cleared one trick does not clear the next");
        full.AfterCards(4).ClearTable(Me, full.Game!.Moment).HasFullTrick.ShouldBeTrue("a hand meant for the trick before");
    }

    [TestMethod]
    public void Pace_WhileTheGameRuns_ShouldChangeForEverybody()
    {
        // Arrange
        Pace fast = new() { Speed = Speed.Fast, ClearByHand = false };

        // Act
        Room room = Running().ChangePace(Friend, fast);

        // Assert
        room.Pace.ShouldBe(fast);
        Should.Throw<RefusedException>(() => room.ChangePace(Guid.NewGuid(), new Pace())).Refusal.ShouldBe(Refusal.NoSeat);
    }

    [TestMethod]
    public void NextRound_WhenEverybodyIsAway_ShouldWaitUntilSomebodyWantsIt()
    {
        // Act
        Room over = Running().AfterBidding().AfterCards(36);
        Room alone = over.SetPresence(Me, isPresent: false).SetPresence(Friend, isPresent: false);

        // Assert
        alone.NeedsDeal.ShouldBeFalse();
        alone.SetPresence(Me, isPresent: true).GetReady(Me, isReady: true).NeedsDeal.ShouldBeTrue("the friend is still away");
        over.GetReady(Me, isReady: true).NeedsDeal.ShouldBeFalse("the friend still looks at the result");
    }

    [TestMethod]
    public void View_ForAVisitor_ShouldShowTheTableButNoCards()
    {
        RoomView view = RoomView.Of(Running(), Guid.NewGuid());

        view.Me.ShouldBeNull();
        view.Game.ShouldBeNull();
        view.IsPlaying.ShouldBeTrue();
    }
}
