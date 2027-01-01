using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Rooms;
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
        Should.Throw<RefusedException>(() => Table().Clear(Me, Beat)).Refusal.ShouldBe(Refusal.NotAllowedNow);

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
    public void Seat_LeftInARunningGame_ShouldBeFreeWhileAnAiGoesOn()
    {
        // Act
        Room room = Running().Leave(Friend);

        // Assert
        room.HolderOf(Beat).ShouldBeNull();
        room.AiOf(Beat).ShouldNotBeNull();
        room.IsPlaying.ShouldBeTrue();
    }

    [TestMethod]
    public void Table_ThatIsNotShared_ShouldBeNobodyElsesBusiness()
    {
        // Arrange
        Guid eva = Guid.NewGuid();
        Room[] rooms = [Alone(), Alone().Ready(Me).Deal(SomeDeal(), Anna), Alone().Leave(Me)];

        // Assert
        rooms.ShouldAllBe(room => Seat.All.All(seat => room.AgainstSitting(eva, seat) == Refusal.SeatTaken));
        Should.Throw<RefusedException>(() => Alone().ChangeListing(Me, isListed: true)).Refusal.ShouldBe(Refusal.NotAllowedNow);
        Room.Open("ABC234", Me, "", isShared: false, isListed: true).IsListed.ShouldBeFalse("whatever the server does with new tables");
        Alone().Ready(Me).NeedsDeal.ShouldBeTrue("nobody is missing");
    }

    [TestMethod]
    [DataRow(" ")]
    [DataRow("Annegret von und zu Jass")]
    public void Name_ThatIsNone_ShouldOnlyDoAlone(string name)
    {
        // Assert
        Should.Throw<RefusedException>(() => Room.Open("ABC234", Me, name, isShared: true, isListed: false))
            .Refusal.ShouldBe(Refusal.NameMissing);
        Should.Throw<RefusedException>(() => Table().Sit(Guid.NewGuid(), name, Carla)).Refusal.ShouldBe(Refusal.NameMissing);
        Room.Open("ABC234", Me, name, isShared: false, isListed: false).HolderOf(Anna)!.Name.ShouldBeEmpty("nobody reads it");
        Table().Sit(Guid.NewGuid(), " Eva ", Carla).HolderOf(Carla)!.Name.ShouldBe("Eva");
    }

    [TestMethod]
    public void Ais_OfATable_ShouldAllHaveNamesOfTheirOwn() => Seat.All.Select(Table().AiNameOf).ShouldBeUnique();

    [TestMethod]
    public void Levels_ShouldCountForWhateverAnAiPlaysOnTheSeat()
    {
        // Arrange
        Room room = Table().Ready(Me).ChangeLevels(Friend, [AiLevel.Strong, AiLevel.Beginner, AiLevel.Good, AiLevel.Strong]);

        // Act
        Room running = room.Ready(Friend).Deal(SomeDeal(), Anna);

        // Assert
        room.Ready.ShouldBe([Anna], "the rules are what one agrees to");
        running.AiOf(Carla).ShouldBe(AiLevel.Good.Settings);
        running.AiOf(Beat).ShouldBeNull("he plays himself");
        running.Leave(Friend).AiOf(Beat).ShouldBe(AiLevel.Beginner.Settings);
        running.SetPresence(Friend, isPresent: false).StandIn(Me, Beat).AiOf(Beat).ShouldBe(AiLevel.Beginner.Settings);
    }

    [TestMethod]
    public void Levels_ShouldBeRefusedWhereTheyMakeNoSense()
    {
        AiLevel[] weak = [AiLevel.Beginner, AiLevel.Beginner, AiLevel.Beginner, AiLevel.Beginner];

        Should.Throw<RefusedException>(() => Table().ChangeLevels(Me, weak[1..])).Refusal.ShouldBe(Refusal.SettingNotPossible);
        Should.Throw<RefusedException>(() => Table().ChangeLevels(Guid.NewGuid(), weak)).Refusal.ShouldBe(Refusal.NoSeat);
        Should.Throw<RefusedException>(() => Running().ChangeLevels(Me, weak)).Refusal.ShouldBe(Refusal.GameIsRunning);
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
        ready.Sit(eva, "Eva", Dario).Ready.ShouldBe([Anna, Beat], "somebody new does not take it back");
        ready.Sit(Friend, "Beat", Dario).Sit(eva, "Eva", Beat).Ready.ShouldBe([Anna], "he sits elsewhere");
        Running().AfterBidding().AfterCards(36).Ready(Friend).Leave(Friend).Sit(eva, "Eva", Beat).Ready.ShouldBeEmpty("Beat has left");
    }

    [TestMethod]
    public void Cards_ShouldNotBeDealtBecauseSomebodyGoes()
    {
        // Arrange: Anna wants to start with two AIs, and waits for Beat
        Room waiting = Table().Ready(Me);

        // Act
        Room left = waiting.Leave(Friend);
        Room takenOff = waiting.SetPresence(Friend, isPresent: false).Clear(Me, Beat);

        // Assert
        left.NeedsDeal.ShouldBeFalse("with three AIs she has not agreed");
        takenOff.NeedsDeal.ShouldBeFalse();
        takenOff.Ready(Me).NeedsDeal.ShouldBeTrue();
        Running().AfterBidding().AfterCards(36).Ready(Me).Leave(Friend).NeedsDeal.ShouldBeTrue("a running game goes on");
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
    public void Strangers_ShouldBeThePeopleToWhomTheCardsWereDealtWhateverHappensDuringTheRound()
    {
        // Arrange: Anna and Beat are opponents, and each of them has an AI as partner
        Room room = Running();

        // Act
        Room stoodIn = room.SetPresence(Friend, isPresent: false).StandIn(Me, Beat);
        Room joined = room.Sit(Guid.NewGuid(), "Eva", Carla);

        // Assert
        Table().Strangers.ShouldBeEmpty("nobody has cards yet");
        room.Strangers.ShouldBe([Anna, Beat]);
        stoodIn.Strangers.ShouldBe([Anna, Beat], "what Beat has bid was still a person's");
        room.Leave(Friend).Strangers.ShouldBe([Anna, Beat], "the same if he goes for good");
        joined.Strangers.ShouldBe([Anna, Beat], "an AI plays Carla's round to its end");
    }

    [TestMethod]
    public void Strangers_OfTheNextRound_ShouldBeWhoeverPlaysThemselvesByThen()
    {
        // Arrange: during the first round an AI stands in for Beat, and Eva comes
        Room over = Running()
            .SetPresence(Friend, isPresent: false)
            .StandIn(Me, Beat)
            .Sit(Guid.NewGuid(), "Eva", Carla)
            .AfterBidding()
            .AfterCards(36);

        // Act
        Room dealt = over.Ready(Me).Deal(SomeDeal(2), Anna);

        // Assert
        dealt.Strangers.ShouldBe([Anna, Carla], "the AI has Beat's cards from the beginning");
        dealt.SetPresence(Friend, isPresent: true).Strangers.ShouldBe([Anna, Carla], "and has already bid when he comes back");
    }

    [TestMethod]
    public void FreeSeat_InARunningGame_ShouldGoToSomebodyNewButItsCardsOnlyWithTheNextDeal()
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
        joined.IsNew(Carla).ShouldBeTrue();
        joined.Game.ShouldBe(room.Game);
        dealt.ViewFor(eva)!.Hand.Count.ShouldBe(9);
        dealt.AiOf(Carla).ShouldBeNull();
        dealt.IsNew(Carla).ShouldBeFalse();
        ReasonAgainst(room, eva, Beat).ShouldBe(Refusal.SeatTaken, "somebody sits there");
        ReasonAgainst(room, Friend, Carla).ShouldBe(Refusal.GameIsRunning, "whoever has a seat stays there");
    }

    [TestMethod]
    public void Seat_OfSomebodyNew_ShouldStayWithItsAiUntilTheNextDealAlsoWhenTheyAreThere()
    {
        // Arrange
        Guid eva = Guid.NewGuid();
        Room joined = Running().Sit(eva, "Eva", Carla);

        // Assert
        joined.SetPresence(eva, isPresent: true).AiOf(Carla).ShouldNotBeNull("she is there, but the cards are not hers");
        joined.SetPresence(eva, isPresent: false).IsNew(Carla).ShouldBeTrue();
        joined.Leave(eva).IsNew(Carla).ShouldBeFalse();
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
        Room joined = over.Sit(eva, "Eva", Carla);

        // Assert
        joined.ViewFor(Me).ShouldNotBeNull();
        joined.ViewFor(eva).ShouldBeNull();
        joined.IsNew(Carla).ShouldBeFalse("there is no round for her to wait for");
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
        asked.KeepWaiting.ShouldBe([Anna]);
        asked.SetPresence(Friend, isPresent: false).KeepWaiting.ShouldBeEmpty("there is nobody who waits for Anna");
        asked.After(Answer.Pass, Answer.Pass).KeepWaiting.ShouldBeEmpty("Carla is an AI");
        over.KeepWaiting.ShouldBeEmpty("everybody looks at the result");
        over.Ready(Me).KeepWaiting.ShouldBe([Beat]);
    }

    [TestMethod]
    public void GiveUp_ShouldLetTheOthersGoOnUntilTheSilentOneIsBack()
    {
        // Act
        Room before = Table().Ready(Me).GiveUp(Seat.All);
        Room asked = Running().GiveUp(Seat.All);
        Room over = Running().AfterBidding().AfterCards(36).Ready(Me).GiveUp(Seat.All);

        // Assert
        before.Clear(Me, Beat).HolderOf(Beat).ShouldBeNull("before a game somebody else can have the seat");
        asked.StandIn(Friend, Anna).AiOf(Anna).ShouldNotBeNull();
        asked.StandIn(Friend, Anna).SetPresence(Me, isPresent: true).AiOf(Anna).ShouldBeNull();
        over.NeedsDeal.ShouldBeTrue();
    }

    [TestMethod]
    public void OwnSeat_OfSomebodyWhoWasGivenUp_ShouldNeitherBeClearedNorPlayedByAnAiThroughThemselves()
    {
        Should.Throw<RefusedException>(() => Running().GiveUp(Seat.All).StandIn(Me, Anna)).Refusal.ShouldBe(Refusal.NotAllowedNow);
        Should.Throw<RefusedException>(() => Table().SetPresence(Me, isPresent: false).Clear(Me, Anna))
            .Refusal.ShouldBe(Refusal.NotAllowedNow);
    }

    [TestMethod]
    public void Command_ShouldDoWhatItSays()
    {
        // Arrange
        Pace fast = new() { Speed = Speed.Fast, ClearByHand = false };
        AiLevel[] levels = [AiLevel.Beginner, AiLevel.Good, AiLevel.Strong, AiLevel.Strong];
        Room full = Running().AfterBidding().AfterCards(4);
        int moment = full.Game!.Moment;
        (Room Room, RoomCommand Command, Func<Room, bool> IsDone)[] wishes =
        [
            (Table(), new Sit("Eva", Dario), room => room.HolderOf(Dario) is { Name: "Eva" }),
            (Table(), new Leave(), room => room.HolderOf(Anna) is null),
            (Table(), new GetReady(IsReady: true, RuleSet.House), room => room.IsReady(Anna)),
            (Table().Ready(Me), new GetReady(IsReady: false, RuleSet.House), room => !room.IsReady(Anna)),
            (Running(), new GiveAnswer(Answer.Pass.Number, Moment: 0), room => room.Game!.Round.Asked == Beat),
            (full, new ClearTable(moment), room => !room.HasFullTrick),
            (full, new ClearTable(moment - 4), room => room.HasFullTrick),
            (Table(), new ChangePace(fast), room => room.Pace == fast),
            (Table(), new ChangeListing(IsListed: false), room => !room.IsListed),
            (Table(), new ChangeRules(RuleSet.Published), room => room.Rules == RuleSet.Published),
            (Table(), new ChangeLevels(levels), room => room.Levels.SequenceEqual(levels)),
            (Table().SetPresence(Friend, isPresent: false), new ClearSeat(Beat), room => room.HolderOf(Beat) is null),
            (Running().SetPresence(Friend, isPresent: false), new StandIn(Beat), room => room.AiOf(Beat) is not null),
        ];

        // Assert
        wishes.ShouldAllBe(wish => wish.IsDone(wish.Room.Do(Me, wish.Command)));
        Refused(Table(), new GetReady(IsReady: true, RuleSet.Published)).ShouldBe(Refusal.TooLate);
        Refused(Running(), new GiveAnswer(Answer.Pass.Number, Moment: 1)).ShouldBe(Refusal.TooLate);

        static Refusal Refused(Room room, RoomCommand command) => Should.Throw<RefusedException>(() => room.Do(Me, command)).Refusal;
    }

    private static Refusal ReasonAgainst(Room room, Guid person, Seat seat) =>
        Should.Throw<RefusedException>(() => room.Sit(person, "Eva", seat)).Refusal;
}
