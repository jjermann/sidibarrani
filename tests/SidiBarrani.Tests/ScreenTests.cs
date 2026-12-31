using System;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rooms;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Server.Screens;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>What a person sees, always from their own seat.</summary>
[TestClass]
public sealed class ScreenTests
{
    [TestMethod]
    public void Seats_ShouldLieAroundTheOwnOne()
    {
        RoomScreen screen = RoomScreenMapper.Map(RoomView.Of(Running(), Friend), left: null);

        screen.Seats.Select(seat => (seat.Place, seat.Seat)).ShouldBe([(Place.Me, Beat), (Place.Right, Carla), (Place.Partner, Dario), (Place.Left, Anna)]);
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
        SeatOf(screen, Place.Left).LastCall.ShouldBe(new CallScreen(4, AnswerKind.Pass), "a \"nothing\" does not count, or its number would tell");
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
        ScreenOf(called.After(Answer.Nothing, Answer.Barrani)).Table!.Contract!.DoubledBy.ShouldBe(Place.Partner, "Carla has called the Barrani");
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
        ResultScreen others = RoomScreenMapper.Map(RoomView.Of(over.Cleared(), Friend), left: null).Table!.Result!;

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
        RoomScreenMapper.Map(RoomView.Of(over, Friend), left: null).Table!.Result!.HasWon.ShouldBe(!isAnnasTeam);
    }

    private static RoomScreen ScreenOf(Room room) => RoomScreenMapper.Map(RoomView.Of(room, Me), left: null);

    private static SeatScreen SeatOf(RoomScreen screen, Place place) => screen.Seats.Single(seat => seat.Place == place);
}
