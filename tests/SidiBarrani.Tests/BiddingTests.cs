using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

[TestClass]
public sealed class BiddingTests
{
    [TestMethod]
    public void Bidding_AfterABidAndAPass_ShouldAskTheOtherOpponentAboutASidiFirst()
    {
        // Act
        Round round = SomeRound().After(Bid(80), Answer.Pass);

        // Assert
        round.Asked.ShouldBe(Dario);
        round.Question.ShouldBe(Question.SidiOrNothing);
        round.AllowedFor(Dario).ShouldBe([Answer.Nothing, Answer.Sidi]);
        round.After(Answer.Nothing).Asked.ShouldBe(Carla);
    }

    [TestMethod]
    public void Bidding_WhenTheOtherOpponentAnswersEarly_ShouldNotAskAgain()
    {
        // Arrange
        Round round = SomeRound().After(Bid(80));

        // Act
        Round early = round.With(Dario, Answer.Nothing);

        // Assert
        early.Asked.ShouldBe(Beat);
        early.After(Answer.Pass).Asked.ShouldBe(Carla);
        early.AllowedFor(Dario).ShouldBe([Answer.Sidi], "a Sidi stays possible until the own pass");
    }

    [TestMethod]
    public void Bidding_AfterAnEarlySidi_ShouldAskTheBidderAboutABarraniAndLetThePartnerCallIt()
    {
        // Act
        Round round = SomeRound().After(Bid(80)).With(Dario, Answer.Sidi);

        // Assert
        round.Asked.ShouldBe(Anna);
        round.Question.ShouldBe(Question.BarraniOrNothing);
        round.With(Carla, Answer.Barrani).Bidding.Doubled.ShouldBe(Doubling.SidiAndBarrani);
        round.After(Answer.Nothing, Answer.Nothing).Question.ShouldBe(Question.PlayCard);
    }

    [TestMethod]
    public void Bidding_WhenAllOthersPass_ShouldBeOver()
    {
        // Act
        Round round = SomeRound().After(Answer.Pass, Bid(50), Answer.Pass, Answer.Nothing, Answer.Pass, Answer.Pass);

        // Assert
        round.Bidding.IsOver.ShouldBeTrue();
        round.Bidding.HighestBy.ShouldBe(Beat);
        round.Asked.ShouldBe(Anna, "by the house rules whoever spoke first plays the first card, even after a pass");
    }

    [TestMethod]
    public void Bidding_WhenNobodyBids_ShouldEndTheRoundWithoutAResult()
    {
        // Act
        Round round = SomeRound().After(Answer.Pass, Answer.Pass, Answer.Pass, Answer.Pass);

        // Assert
        round.IsOver.ShouldBeTrue();
        round.Result.ShouldBeNull();
    }

    [TestMethod]
    public void Sidi_BeforeAnybodyHasBid_ShouldNotBePossible() => SomeRound().After(Answer.Pass).AllowedFor(Dario).ShouldBeEmpty();

    [TestMethod]
    public void Sidi_OutOfTurn_ShouldStayPossibleWhileTheBiddersPartnerThinks() =>
        SomeRound().After(Bid(80), Answer.Pass, Answer.Nothing).AllowedFor(Dario).ShouldBe([Answer.Sidi]);

    [TestMethod]
    public void Bidding_AfterAGeneral_ShouldAskOnlyTheOpponents()
    {
        // Act
        Round round = SomeRound().After(Bid(RuleSet.GeneralPoints), Answer.Pass);

        // Assert
        round.Asked.ShouldBe(Dario);
        round.AllowedFor(Dario).ShouldBe([Answer.Pass, Answer.Sidi]);
        round.After(Answer.Pass).Question.ShouldBe(Question.PlayCard);
    }

    [TestMethod]
    public void Bidding_ByThePublishedRules_ShouldCloseTheSidiOnceTheNextHasSpoken()
    {
        // Arrange
        Round round = SomeRound(RuleSet.Published).After(Bid(80));

        // Assert
        round.Asked.ShouldBe(Dario);
        Round next = round.After(Answer.Nothing);
        next.AllowedFor(Beat).ShouldContain(Answer.Sidi);
        next.After(Answer.Pass, Answer.Pass).AllowedFor(Dario).ShouldNotContain(Answer.Sidi);
    }

    [TestMethod]
    public void Bidding_ByThePublishedRules_ShouldLetTheHighestBidderLead()
    {
        // Act
        Round round = SomeRound(RuleSet.Published).After(Answer.Pass, Bid(50), Answer.Nothing, Answer.Pass, Answer.Pass, Answer.Pass);

        // Assert
        round.Bidding.IsOver.ShouldBeTrue();
        round.Asked.ShouldBe(Beat);
    }

    [TestMethod]
    public void Bidding_WhenPassingMeansOut_ShouldNotLetThatSeatBidAgain()
    {
        // Arrange
        RuleSet rules = RuleSet.House with { AfterPassing = AfterPassing.OutForThisRound };

        // Act
        Round round = SomeRound(rules).After(Answer.Pass, Bid(50), Answer.Pass, Answer.Nothing, Answer.Pass);

        // Assert
        round.Asked.ShouldBe(Anna);
        round.AllowedFor(Anna).ShouldBe([Answer.Pass, Answer.Sidi], "whoever is out can no longer bid, but still say Sidi");
    }
}
