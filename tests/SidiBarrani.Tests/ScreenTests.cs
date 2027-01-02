using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Rooms;
using SidiBarrani.Rooms.Screens;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>What a person sees, always from their own seat.</summary>
[TestClass]
public sealed class ScreenTests
{
    [TestMethod]
    public void Seats_ShouldLieAroundTheOwnOne()
    {
        RoomScreen screen = RoomScreenMapper.Map(Running(), Friend, left: null);

        screen.Seats.Select(seat => (seat.Place, seat.Seat))
            .ShouldBe([(Place.Me, Beat), (Place.Right, Carla), (Place.Partner, Dario), (Place.Left, Anna)]);
    }

    [TestMethod]
    public void Screen_OfAVisitor_ShouldShowWhoPlaysButNothingOfTheGame()
    {
        RoomScreen screen = RoomScreenMapper.Map(Running(), Guid.NewGuid(), left: null);

        screen.IsPlaying.ShouldBeTrue();
        screen.IsSeated.ShouldBeFalse();
        screen.Table.ShouldBeNull();
        screen.Seats.ShouldAllBe(seat => !seat.IsMe && !seat.IsAsked && seat.LastCall == null);
        screen.Seats.Select(seat => seat.CanSit).ShouldBe([false, false, true, true], "where AIs play somebody can sit down");
    }

    [TestMethod]
    public void FreeSeat_ShouldAlreadyNameItsAi()
    {
        // Act
        SeatScreen free = SeatOf(ScreenOf(Table().ChangeLevels(Me, [.. Enumerable.Repeat(AiLevel.Good, 4)])), Place.Partner);
        SeatScreen held = SeatOf(ScreenOf(Table()), Place.Right);

        // Assert
        (free.IsFree, free.Name, free.Level).ShouldBe((true, Table().AiNameOf(Carla), AiLevel.Good));
        (held.IsFree, held.Name).ShouldBe((false, "Beat"));
    }

    [TestMethod]
    public void Screen_OfATableAlone_ShouldSayThatNobodyElseCanCome()
    {
        // Act
        RoomScreen alone = ScreenOf(Alone());
        RoomScreen shared = ScreenOf(Table());

        // Assert
        (alone.IsShared, alone.CanInvite).ShouldBe((false, false));
        (shared.IsShared, shared.CanInvite).ShouldBe((true, true));
        RoomScreenMapper.Map(Alone(), Guid.NewGuid(), left: null).Seats.ShouldAllBe(seat => !seat.CanSit);
    }

    [TestMethod]
    public void Screen_OfSomebodyWhoTakesOverWithTheNextDeal_ShouldShowNothingOfTheGameAndTheOthersThatAnAiStillPlays()
    {
        // Arrange
        Guid eva = Guid.NewGuid();
        Room joined = Running().Sit(eva, "Eva", Carla);

        // Act
        RoomScreen hers = RoomScreenMapper.Map(joined, eva, left: null);
        SeatScreen forOthers = SeatOf(ScreenOf(joined), Place.Partner);

        // Assert
        (hers.IsSeated, hers.IsPlaying, hers.Table).ShouldBe((true, true, null));
        (forOthers.Name, forOthers.IsFree, forOthers.IsNew, forOthers.CanStandIn).ShouldBe(("Eva", false, true, false));
    }

    [TestMethod]
    public void RulesBy_ShouldNameWhoeverHasChosenThemToTheOthersOnly()
    {
        // Arrange
        Room changed = Table().Agree(Friend, RuleSet.Published);

        // Assert
        ScreenOf(Table()).RulesBy.ShouldBeNull("Anna has opened the table");
        RoomScreenMapper.Map(Table(), Friend, left: null).RulesBy.ShouldBe("Anna");
        ScreenOf(changed).RulesBy.ShouldBe("Beat");
        RoomScreenMapper.Map(changed, Friend, left: null).RulesBy.ShouldBeNull();
        ScreenOf(changed.Leave(Friend)).RulesBy.ShouldBe("Beat", "the rules stay, also when he goes");
    }

    [TestMethod]
    public void CountAlongBy_ShouldNameWhoeverHasSwitchedItLastToTheOthersOnly()
    {
        // Arrange: in the middle of a game Beat has the table count along
        Room switched = Running().ChangePace(Friend, new Pace { CountAlong = true });

        // Assert
        ScreenOf(switched).CountAlongBy.ShouldBe("Beat");
        RoomScreenMapper.Map(switched, Friend, left: null).CountAlongBy.ShouldBeNull();
        ScreenOf(switched.ChangePace(Me, switched.Pace with { Speed = Speed.Fast })).CountAlongBy.ShouldBe("Beat", "only the speed is hers");
        ScreenOf(switched.ChangePace(Me, new Pace())).CountAlongBy.ShouldBeNull();
    }

    [TestMethod]
    public void HasNewRules_ShouldTellWhetherAnotherGameWouldBeTheSame()
    {
        // Arrange: a game of one round
        Room over = Table().Agree(Me, RuleSet.House with { Target = 100 }).Deal(SomeDeal(), Anna).AfterBidding().AfterCards(36).Cleared();

        // Assert
        ScreenOf(Table().Agree(Me, RuleSet.Published)).HasNewRules.ShouldBeFalse("nothing was played yet");
        ScreenOf(over).HasNewRules.ShouldBeFalse();
        ScreenOf(over.Agree(Me, RuleSet.Published)).HasNewRules.ShouldBeTrue();
    }

    [TestMethod]
    public void Seat_LeftInARunningGame_ShouldBeMarkedForWhoeverHasItsCards()
    {
        // Arrange
        Room left = Running().Leave(Friend);

        // Act
        RoomScreen his = RoomScreenMapper.Map(left, Friend, left: null);
        RoomScreen afterEva = RoomScreenMapper.Map(left.Sit(Guid.NewGuid(), "Eva", Beat), Friend, left: null);

        // Assert
        his.Seats.Where(seat => seat.CanSit).Select(seat => (seat.Seat, seat.IsLeftByMe))
            .ShouldBe([(Beat, true), (Carla, false), (Dario, false)], ignoreOrder: true);
        afterEva.Seats.ShouldAllBe(seat => !seat.IsLeftByMe);
    }

    [TestMethod]
    public void WaitingFor_BeforeTheFirstRound_ShouldAlsoNameSomebodyWhoIsAway() =>
        ScreenOf(Table().SetPresence(Friend, isPresent: false).Ready(Me)).WaitingFor.ShouldBe(["Beat"]);

    [TestMethod]
    public void Screen_InEveryState_ShouldOfferExactlyWhatTheRoomCarriesOut()
    {
        // Arrange
        Guid visitor = Guid.NewGuid();
        Room over = Running().AfterBidding().AfterCards(36);
        Room[] rooms =
        [
            Alone(),
            Alone().Ready(Me).Deal(SomeDeal(), Anna),
            Table(),
            Table().SetPresence(Friend, isPresent: false),
            Running(),
            Running().Leave(Friend),
            Running().SetPresence(Friend, isPresent: false),
            Running().SetPresence(Friend, isPresent: false).StandIn(Me, Beat),
            over,
            over.SetPresence(Friend, isPresent: false),
            Table().SetPresence(Me, isPresent: false),
            Running().GiveUp(Seat.All),
            Running().Sit(visitor, "Eva", Carla),
            over.Sit(visitor, "Eva", Carla),
        ];

        foreach ((Room room, Guid person) in rooms.SelectMany(room => new[] { Me, Friend, visitor }.Select(person => (room, person))))
        {
            // Act
            RoomScreen screen = RoomScreenMapper.Map(room, person, left: null);

            // Assert
            screen.CanGetReady.ShouldBe(IsCarriedOut(() => room.GetReady(person, isReady: true, room.Rules)));
            screen.CanSetUp.ShouldBe(IsCarriedOut(() => room.Agree(person, RuleSet.Published)));
            screen.CanSetUp.ShouldBe(IsCarriedOut(() => room.ChangeLevels(person, room.Levels)));
            screen.CanInvite.ShouldBe(IsCarriedOut(() => room.ChangeListing(person, isListed: true)));

            foreach (SeatScreen seat in screen.Seats)
            {
                seat.CanSit.ShouldBe(IsCarriedOut(() => room.Sit(person, "Eva", seat.Seat)));
                seat.CanClear.ShouldBe(IsCarriedOut(() => room.Clear(person, seat.Seat)));
                seat.CanStandIn.ShouldBe(IsCarriedOut(() => room.StandIn(person, seat.Seat)));
            }
        }

        static bool IsCarriedOut(Action command)
        {
            try
            {
                command();

                return true;
            }
            catch (RefusedException)
            {
                return false;
            }
        }
    }

    [TestMethod]
    public void Calls_OfTheSeats_ShouldShowWhoSaidWhatAndWhoWouldLead()
    {
        // Act: Carla passes, Anna says nothing to the question about a Sidi, Dario passes
        RoomScreen screen = ScreenOf(Running().After(Bid(50), Bid(60), Answer.Pass, Answer.Nothing, Answer.Pass));

        // Assert
        SeatOf(screen, Place.Me).LastCall.ShouldBe(new CallScreen(1, AnswerKind.Bid));
        SeatOf(screen, Place.Me).PlaysFirst.ShouldBeTrue("by the house rules whoever spoke first leads");
        SeatOf(screen, Place.Right).LastBid.ShouldBe(new Bid(60, GameType.Hearts));
        SeatOf(screen, Place.Left)
            .LastCall.ShouldBe(new CallScreen(4, AnswerKind.Pass), "a \"nothing\" does not count, or its number would tell");
    }

    [TestMethod]
    public void Bid_OfASeatThatHasPassedSince_ShouldStayVisible()
    {
        // Act: Anna bids 50, Dario 60, and Anna passes
        RoomScreen screen = ScreenOf(Running().After(Bid(50), Answer.Pass, Answer.Nothing, Answer.Pass, Bid(60), Answer.Pass));

        // Assert
        SeatOf(screen, Place.Me).LastCall!.Kind.ShouldBe(AnswerKind.Pass);
        SeatOf(screen, Place.Me).LastBid.ShouldBe(new Bid(50, GameType.Hearts));
    }

    [TestMethod]
    public void PlaysFirst_WhenTheHighestBidderLeads_ShouldMoveWithTheBids()
    {
        // Arrange
        Room room = Table().Agree(Me, RuleSet.Published).Deal(SomeDeal(), Anna);

        // Assert
        ScreenOf(room).Seats.ShouldAllBe(seat => !seat.PlaysFirst);
        SeatOf(ScreenOf(room.After(Bid(50))), Place.Me).PlaysFirst.ShouldBeTrue();
        SeatOf(ScreenOf(room.After(Bid(50), Answer.Nothing, Bid(60))), Place.Right).PlaysFirst.ShouldBeTrue();
    }

    [TestMethod]
    public void Bids_ShouldStartWithTheSuitOfWhichOneHasMost()
    {
        foreach (int seed in Enumerable.Range(0, 20))
        {
            Room room = Table().Deal(SomeDeal(seed), Anna);
            CardSet hand = room.Game!.Round.HandOf(Anna);

            Suit chosen = (Suit)ScreenOf(room).Table!.Bids!.StartWith;

            hand.OfSuit(chosen).Count.ShouldBe(Enum.GetValues<Suit>().Max(suit => hand.OfSuit(suit).Count));
        }
    }

    [TestMethod]
    public void Trick_ShouldMarkTheCardThatIsAhead()
    {
        // Arrange
        Room room = Running().AfterBidding().AfterCards(3);

        // Act
        TrickCard ahead = ScreenOf(room).Table!.Trick.Single(card => card.IsWinning);

        // Assert
        ahead.Place.ShouldBe((Place)room.Game!.Round.Play.BestBy.StepsAfter(Anna));
        Enumerable.Range(1, 9).Select(tricks => ScreenOf(Running().AfterBidding().AfterCards(tricks * 4)).Table!)
            .ShouldContain(table => table.Trick[0].IsWinning == false, "whoever leads does not always win");
    }

    [TestMethod]
    public void Sidi_OnceCalled_ShouldStayOnTheContractWithItsCaller()
    {
        // Arrange
        Room called = Running().After(Bid(80), Answer.Sidi);

        // Act
        TableScreen bidding = ScreenOf(called).Table!;
        TableScreen playing = ScreenOf(called.After(Answer.Nothing, Answer.Nothing).AfterCards(5)).Table!;

        // Assert
        bidding.Contract.ShouldBe(new ContractScreen(new Bid(80, GameType.Hearts), Place.Me, Doubling.Sidi, Place.Right));
        playing.Contract.ShouldBe(bidding.Contract);
        ScreenOf(called.After(Answer.Nothing, Answer.Barrani)).Table!.Contract!.DoubledBy.ShouldBe(
            Place.Partner,
            "Carla has called the Barrani");
    }

    [TestMethod]
    public void Bids_WhileSomebodyElseIsAsked_ShouldAlreadyBeKnown()
    {
        // Act
        TableScreen waiting = ScreenOf(Running().After(Bid(80))).Table!;
        TableScreen doubled = ScreenOf(Running().After(Bid(80), Answer.Sidi)).Table!;

        // Assert
        waiting.IsMyTurn.ShouldBeFalse();
        waiting.Bids!.Steps[0].Points.ShouldBe(90);
        doubled.Bids.ShouldBeNull("nobody can bid after a Sidi");
    }

    [TestMethod]
    public void FullTrick_ShouldLieOnTheTableAndThenBeTheLastOne()
    {
        // Arrange
        Room full = Running().AfterBidding().AfterCards(8);

        // Act
        TableScreen lying = ScreenOf(full).Table!;
        TableScreen away = ScreenOf(full.Cleared()).Table!;

        // Assert
        lying.IsTrickFull.ShouldBeTrue();
        lying.Trick.Count.ShouldBe(4);
        lying.LastTrick.Count.ShouldBe(4);
        lying.LastTrick.ShouldNotBe(lying.Trick);
        away.IsTrickFull.ShouldBeFalse();
        away.Trick.ShouldBeEmpty();
        away.LastTrick.ShouldBe(lying.Trick);
    }

    [TestMethod]
    public void Result_ShouldComeOnceTheLastTrickIsAwayAndBeSeenFromTheOwnSide()
    {
        // Arrange
        Room over = Running().AfterBidding().AfterCards(36);

        // Act
        ResultScreen mine = ScreenOf(over.Cleared()).Table!.Result!;
        ResultScreen others = RoomScreenMapper.Map(over.Cleared(), Friend, left: null).Table!.Result!;

        // Assert
        ScreenOf(over).Table!.Result.ShouldBeNull("the last trick is still there");
        ScreenOf(over).Table!.Score.ShouldBe(default, "and the score would give the result away");
        ScreenOf(over.Cleared()).Table!.Score.ShouldBe(mine.Written);
        others.IsMade.ShouldBe(mine.IsMade);
        others.IsRoundWon.ShouldBe(!mine.IsRoundWon);
        mine.IsRoundWon.ShouldBe(mine.IsMade, "Anna has bid");
        mine.Written.ShouldBe(new UsAndThem(over.Game!.Score.First, over.Game.Score.Second), "Anna is in the first team");
        others.Written.ShouldBe(new UsAndThem(mine.Written.Them, mine.Written.Us));
        others.Lines.Select(line => line.Kind).ShouldBe(mine.Lines.Select(line => line.Kind));
    }

    [TestMethod]
    public void Game_WhenWon_ShouldBeCalledSoToTheWinnersOnly()
    {
        // Arrange: a game of one round
        Room over = Table().Agree(Me, RuleSet.House with { Target = 100 }).Deal(SomeDeal(), Anna).AfterBidding().AfterCards(36).Cleared();
        bool isAnnasTeam = over.Game!.Winner == Team.First;

        // Assert
        over.Game.Winner.ShouldNotBeNull();
        ScreenOf(over).Table!.Result!.HasWon.ShouldBe(isAnnasTeam);
        RoomScreenMapper.Map(over, Friend, left: null).Table!.Result!.HasWon.ShouldBe(!isAnnasTeam);
    }

    private static RoomScreen ScreenOf(Room room) => RoomScreenMapper.Map(room, Me, left: null);

    private static SeatScreen SeatOf(RoomScreen screen, Place place) => screen.Seats.Single(seat => seat.Place == place);
}
