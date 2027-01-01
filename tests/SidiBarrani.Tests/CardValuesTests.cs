using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Tests;

/// <summary>The table of docs/rules.md → How a game runs: order and points of the cards.</summary>
[TestClass]
public sealed class CardValuesTests
{
    [TestMethod]
    [DataRow(GameType.Hearts, "jack 9 ace king queen 10 8 7 6")]
    [DataRow(GameType.Spades, "ace king queen jack 10 9 8 7 6")]
    [DataRow(GameType.Obenabe, "ace king queen jack 10 9 8 7 6")]
    [DataRow(GameType.Undenufe, "6 7 8 9 10 jack queen king ace")]
    public void Hearts_InEveryGameType_ShouldHaveTheirOrder(GameType type, string highestFirst) =>
        string.Join(
                ' ',
                CardSet.AllOf(Suit.Hearts)
                    .ToList()
                    .OrderByDescending(card => CardValues.Strength(type, card))
                    .Select(card => card.Code.Split('-')[1]))
            .ShouldBe(highestFirst);

    [TestMethod]
    // From six to ace
    [DataRow(GameType.Hearts, ElevenInUndenufe.Six, new[] { 0, 0, 0, 14, 10, 20, 3, 4, 11 })]
    [DataRow(GameType.Spades, ElevenInUndenufe.Six, new[] { 0, 0, 0, 0, 10, 2, 3, 4, 11 })]
    [DataRow(GameType.Obenabe, ElevenInUndenufe.Six, new[] { 0, 0, 8, 0, 10, 2, 3, 4, 11 })]
    [DataRow(GameType.Undenufe, ElevenInUndenufe.Six, new[] { 11, 0, 8, 0, 10, 2, 3, 4, 0 })]
    [DataRow(GameType.Undenufe, ElevenInUndenufe.Ace, new[] { 0, 0, 8, 0, 10, 2, 3, 4, 11 })]
    public void Hearts_InEveryGameType_ShouldHaveTheirPoints(GameType type, ElevenInUndenufe eleven, int[] points) =>
        CardSet.AllOf(Suit.Hearts).ToList().Select(card => CardValues.Points(type, card, eleven)).ShouldBe(points);

    [TestMethod]
    public void AllCards_InEveryGameType_ShouldMake152Points()
    {
        foreach (GameType type in GameTypes.All)
        {
            CardSet.Full.ToList()
                .Sum(card => CardValues.Points(type, card, ElevenInUndenufe.Six))
                .ShouldBe(CardValues.AllPoints - CardValues.LastTrick);
        }
    }
}
