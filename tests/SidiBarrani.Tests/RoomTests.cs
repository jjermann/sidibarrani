using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Server.Rooms;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

[TestClass]
public sealed class RoomTests
{
    [TestMethod]
    public void Room_ShouldDealOnlyWhenEveryPersonIsReady()
    {
        Table().Ready(Me).NeedsDeal.ShouldBeFalse();
        Table().Ready(Me).Ready(Friend).NeedsDeal.ShouldBeTrue();
    }

    [TestMethod]
    public void Room_BeforeTheFirstRound_ShouldWaitForSomebodyWhoIsAway()
    {
        Room room = Table().SetPresence(Friend, isPresent: false).Ready(Me);

        room.NeedsDeal.ShouldBeFalse();
        room.NotReady.ShouldBe([Beat]);
        Room ready = Table().Ready(Me).Ready(Friend).SetPresence(Friend, isPresent: false);
        ready.NeedsDeal.ShouldBeFalse("he has said so and then locked his phone");
        ready.SetPresence(Friend, isPresent: true).NeedsDeal.ShouldBeTrue();
    }

    [TestMethod]
    public void Ready_InTheMiddleOfARound_ShouldBeRefused() =>
        Should.Throw<RefusedException>(() => Running().Ready(Me)).Refusal.ShouldBe(Refusal.NotAllowedNow);

    [TestMethod]
    public void Rules_ThatContradictEachOther_ShouldBeRefused() =>
        Should.Throw<RefusedException>(() => Table().Agree(Me, RuleSet.House with { BidStep = 5 }))
            .Refusal.ShouldBe(Refusal.SettingNotPossible);

    [TestMethod]
    public void Seat_OfSomebodyWhoIsThere_ShouldNotBeCleared() =>
        Should.Throw<RefusedException>(() => Table().Clear(Me, Beat)).Refusal.ShouldBe(Refusal.SeatTaken);

    [TestMethod]
    public void Ready_ForRulesThatHaveJustChanged_ShouldBeRefused()
    {
        // Arrange
        RuleSet seen = Table().Rules;
        Room changed = Table().Agree(Me, RuleSet.Published);

        // Assert
        Should.Throw<RefusedException>(() => changed.GetReady(Friend, isReady: true, seen)).Refusal.ShouldBe(Refusal.TooLate);
        changed.Ready(Friend).Ready.ShouldBe([Beat]);
    }

    [TestMethod]
    public void Rules_WithoutABonusForAMatch_ShouldLoseWhatDependsOnItAndGetItBackWithIt()
    {
        // Act
        Room without = Table().Agree(Me, RuleSet.House with { MatchBonus = false });
        Room again = without.Agree(Me, without.Rules with { General = General.Always });

        // Assert
        without.Rules.ShouldBe(RuleSet.House with { MatchBonus = false, General = General.None });
        again.Rules.ShouldBe(RuleSet.House);
    }

    [TestMethod]
    public void Seat_OfSomebodyWhoLostTheConnection_ShouldStayTheirsWhileTheGameRuns()
    {
        // Act
        Refusal whilePlaying = Should.Throw<RefusedException>(() => Running().SetPresence(Friend, isPresent: false).Clear(Me, Beat))
            .Refusal;
        Room before = Table().SetPresence(Friend, isPresent: false).Clear(Me, Beat);

        // Assert
        whilePlaying.ShouldBe(Refusal.GameIsRunning);
        before.HolderOf(Beat).ShouldBeNull("nobody waits for them before a game");
    }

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
        Table().Ready(Friend).Agree(Me, RuleSet.Published).Ready.ShouldBeEmpty();

    [TestMethod]
    public void Rules_ChangedAndSetBack_ShouldCountAsAgreedAgain()
    {
        // Arrange
        Room agreed = Table().Ready(Friend);

        // Act
        Room back = agreed.Agree(Me, RuleSet.Published).Agree(Me, RuleSet.House);

        // Assert
        back.Ready.ShouldBe([Beat], "he has agreed to exactly these rules");
        agreed.Ready(Me).Agree(Me, RuleSet.Published).Agree(Me, RuleSet.House)
            .Ready.ShouldBe([Beat], "whoever changes the rules still looks for the right ones");
        agreed.Agree(Me, RuleSet.House).ShouldBe(agreed, "a touch on what is in force already changes nothing");
    }

    [TestMethod]
    public void Ready_ShouldStayWithItsPersonAndNotWithTheSeat()
    {
        // Arrange
        Guid eva = Guid.NewGuid();
        Room ready = Table().Ready(Me).Ready(Friend);

        // Assert
        ready.Clear(Me, Dario).Sit(eva, "Eva", Dario).Ready.ShouldBe([Anna, Beat], "somebody new does not take it back");
        ready.Leave(Friend).Sit(eva, "Eva", Beat).Ready.ShouldBe([Anna], "Beat has left");
        ready.SetPresence(Friend, isPresent: false).Clear(Me, Beat).Sit(eva, "Eva", Beat).Ready.ShouldBe([Anna], "he was put off");
        ready.Clear(Me, Dario).Sit(Friend, "Beat", Dario).Sit(eva, "Eva", Beat).Ready.ShouldBe([Anna], "he sits elsewhere");
    }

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
    public void Seat_OfAnAiInARunningGame_ShouldGoToSomebodyNewButItsCardsOnlyWithTheNextDeal()
    {
        // Arrange
        Guid eva = Guid.NewGuid();
        Room room = Running();

        // Act
        Room joined = room.Sit(eva, "Eva", Carla);
        Room dealt = joined.AfterBidding().AfterCards(36).Ready(Me).Ready(Friend).Deal(SomeDeal(2), Anna);

        // Assert
        joined.SeatOf(eva).ShouldBe(Carla);
        joined.ViewFor(eva).ShouldBeNull("otherwise one could look at the cards of every AI, one after the other");
        joined.AiOf(Carla).ShouldNotBeNull("the AI plays the round to its end");
        joined.Game.ShouldBe(room.Game);
        dealt.ViewFor(eva)!.Hand.Count.ShouldBe(9);
        dealt.AiOf(Carla).ShouldBeNull();
        ReasonAgainst(room, eva, Beat).ShouldBe(Refusal.SeatTaken, "somebody sits there");
        ReasonAgainst(room, Friend, Carla).ShouldBe(Refusal.GameIsRunning, "whoever has a seat stays there");
    }

    [TestMethod]
    public void Seat_TakenOverFromAnAi_ShouldBePlayedJustAsWellUntilTheNextDeal()
    {
        // Arrange
        AiSettings weak = AiLevel.Beginner.Settings;
        Guid eva = Guid.NewGuid();
        Room joined = Table().PutAi(Me, Carla, weak).Ready(Me).Ready(Friend).Deal(SomeDeal(), Anna).Sit(eva, "Eva", Carla);

        // Assert
        joined.AiOf(Carla).ShouldBe(weak);
        joined.SetPresence(eva, isPresent: true).AiOf(Carla).ShouldBe(weak, "she is there, but the cards are not hers");
        joined.Leave(eva).AiOf(Carla).ShouldBe(weak, "nobody has become stronger by that");
    }

    [TestMethod]
    public void StandIn_OfSomebodyWhoStaysAway_ShouldGoOnWithTheNextDealButNotAfterTheGame()
    {
        // Arrange
        Room away = Running().SetPresence(Friend, isPresent: false).StandIn(Me, Beat).AfterBidding().AfterCards(36);
        Room shortGame = Table().Agree(Me, RuleSet.House with { Target = 100 }).Deal(SomeDeal(), Anna);

        // Act
        Room dealt = away.Ready(Me).Deal(SomeDeal(2), Anna);
        Room over = shortGame.SetPresence(Friend, isPresent: false).StandIn(Me, Beat).AfterBidding().AfterCards(36);

        // Assert
        dealt.AiOf(Beat).ShouldNotBeNull();
        over.IsPlaying.ShouldBeFalse();
        over.AiOf(Beat).ShouldBeNull("there is nothing to play");
        over.Leave(Friend).LeftBy(Friend).ShouldBeNull("nor cards to come back to");
    }

    [TestMethod]
    public void NextRound_ShouldNotWaitForSomebodyNewWhoIsNotReady()
    {
        Room over = Running().Sit(Guid.NewGuid(), "Eva", Carla).AfterBidding().AfterCards(36);

        over.Ready(Me).Ready(Friend).NeedsDeal.ShouldBeTrue();
    }

    [TestMethod]
    public void Answer_OfSomebodyWhoDoesNotSeeTheCards_ShouldBeRefused()
    {
        // Arrange: Eva sits where an AI plays the round to its end, and that seat is asked
        Guid eva = Guid.NewGuid();
        Room room = Running().Sit(eva, "Eva", Carla).After(Answer.Pass, Answer.Pass);

        // Assert
        Should.Throw<RefusedException>(() => room.Answer(eva, Bid(150), room.Game!.Moment)).Refusal.ShouldBe(Refusal.NotAllowedNow);
    }

    [TestMethod]
    public void NextRound_WhenOnlySomebodyNewIsLeft_ShouldBeTheirs()
    {
        // Arrange: Eva comes during the round, and then everybody else leaves
        Guid eva = Guid.NewGuid();
        Room over = Running().Sit(eva, "Eva", Carla).AfterBidding().AfterCards(36).Leave(Me).Leave(Friend);

        // Act
        Room ready = over.Ready(eva);

        // Assert
        over.NeedsDeal.ShouldBeFalse();
        ready.NeedsDeal.ShouldBeTrue();
        ready.Deal(SomeDeal(2), Anna).ViewFor(eva)!.Hand.Count.ShouldBe(9);
    }

    [TestMethod]
    public void Seat_LeftByMistake_ShouldGiveItsCardsBackButNoOtherOnes()
    {
        // Arrange
        Room left = Running().Leave(Friend);

        // Act
        Room back = left.Sit(Friend, "Beat", Beat);
        Room elsewhere = left.Sit(Friend, "Beat", Dario);

        // Assert
        back.ViewFor(Friend)!.Hand.ShouldBe(left.Game!.Round.HandOf(Beat).ToList());
        back.AiOf(Beat).ShouldBeNull();
        elsewhere.ViewFor(Friend).ShouldBeNull();
    }

    [TestMethod]
    public void Game_ThatIsOver_ShouldNotBeShownToSomebodyWhoComesAfterwards()
    {
        // Arrange: a game of one round
        Guid eva = Guid.NewGuid();
        Room over = Table().Agree(Me, RuleSet.House with { Target = 100 }).Deal(SomeDeal(), Anna).AfterBidding().AfterCards(36);

        // Act
        Room joined = over.Clear(Me, Carla).Sit(eva, "Eva", Carla);

        // Assert
        joined.ViewFor(Me).ShouldNotBeNull();
        joined.ViewFor(eva).ShouldBeNull();
    }

    [TestMethod]
    public void Ready_ShouldStayWhenSomebodyComesBetweenTwoRounds() =>
        Running().AfterBidding().AfterCards(36).Ready(Me).Sit(Guid.NewGuid(), "Eva", Carla).Ready.ShouldBe([Anna]);

    [TestMethod]
    public void Listing_ShouldOnlyBeChangedByThoseAtTheTable()
    {
        Table().ChangeListing(Me, isListed: false).IsListed.ShouldBeFalse();
        Should.Throw<RefusedException>(() => Table().ChangeListing(Guid.NewGuid(), isListed: false)).Refusal.ShouldBe(Refusal.NoSeat);
    }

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
        alone.SetPresence(Me, isPresent: true).Ready(Me).NeedsDeal.ShouldBeTrue("the friend is still away");
        over.Ready(Me).NeedsDeal.ShouldBeFalse("the friend still looks at the result");
    }

    [TestMethod]
    public void KeepWaiting_ShouldBeWhoeverIsAskedOrNotReadyWhileSomebodyElseIsThere()
    {
        // Arrange
        Room asked = Running();
        Room over = asked.AfterBidding().AfterCards(36);

        // Assert
        Table().KeepWaiting.ShouldBeEmpty("nobody is ready yet");
        Table().Ready(Me).KeepWaiting.ShouldBe([Beat]);
        Table().Clear(Me, Dario).Ready(Me).KeepWaiting.ShouldBeEmpty("as long as a seat is free nobody waits for Beat");
        asked.KeepWaiting.ShouldBe([Anna]);
        asked.SetPresence(Friend, isPresent: false).KeepWaiting.ShouldBeEmpty("there is nobody who waits for Anna");
        asked.After(Answer.Pass, Answer.Pass).KeepWaiting.ShouldBeEmpty("Carla is an AI");
        over.KeepWaiting.ShouldBeEmpty("everybody looks at the result");
        over.Ready(Me).KeepWaiting.ShouldBe([Beat]);
    }

    [TestMethod]
    public void GiveUpWaiting_ShouldLetTheOthersGoOnUntilTheSilentOneIsBack()
    {
        // Act
        Room before = Table().Ready(Me).GiveUpWaiting();
        Room asked = Running().GiveUpWaiting();
        Room over = Running().AfterBidding().AfterCards(36).Ready(Me).GiveUpWaiting();

        // Assert
        before.Clear(Me, Beat).HolderOf(Beat).ShouldBeNull("before a game somebody else can have the seat");
        asked.StandIn(Friend, Anna).AiOf(Anna).ShouldNotBeNull();
        asked.StandIn(Friend, Anna).SetPresence(Me, isPresent: true).AiOf(Anna).ShouldBeNull();
        over.NeedsDeal.ShouldBeTrue();
    }

    [TestMethod]
    public void OwnSeat_OfSomebodyWhoWasGivenUp_ShouldNeitherBeClearedNorGivenToAnAiByThemselves()
    {
        Should.Throw<RefusedException>(() => Running().GiveUpWaiting().StandIn(Me, Anna)).Refusal.ShouldBe(Refusal.NotAllowedNow);
        Should.Throw<RefusedException>(() => Table().SetPresence(Me, isPresent: false).Clear(Me, Anna))
            .Refusal.ShouldBe(Refusal.NotAllowedNow);
    }

    private static Refusal ReasonAgainst(Room room, Guid person, Seat seat) =>
        Should.Throw<RefusedException>(() => room.Sit(person, "Eva", seat)).Refusal;
}
