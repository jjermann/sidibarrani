using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Rooms;
using SidiBarrani.Rooms.Api;
using SidiBarrani.Rooms.Screens;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

/// <summary>A phone closes the page whenever it likes, and the table has to come back as it was.</summary>
[TestClass]
public sealed class KeptRoomTests
{
    [TestMethod]
    [DynamicData(nameof(RuleSets))]
    public void KeptRoom_AtEveryMomentOfAGame_ShouldComeBackTheSame(RuleSet rules)
    {
        // Arrange
        Room[] moments = [.. MomentsOf(rules)];

        // Assert
        moments.ShouldContain(room => !room.Game!.Round.Bidding.IsOver, "in the bidding");
        moments.ShouldContain(room => room.HasFullTrick, "with a full trick on the table");
        moments.ShouldContain(room => room.Game!.NeedsDeal, "between two rounds");
        moments.ShouldContain(room => room.Game!.Winner != null, "after the game");

        foreach (Room room in moments)
        {
            PictureOf(Restored(room)).ShouldBe(PictureOf(room));
        }
    }

    [TestMethod]
    public void KeptRoom_BeforeAGame_ShouldKeepWhatWasChosen()
    {
        // Arrange
        Room room = Alone()
            .Agree(Me, RuleSet.Published with { Target = 1500 })
            .ChangeLevels(Me, [AiLevel.Strong, AiLevel.Beginner, AiLevel.Good, AiLevel.Strong])
            .ChangePace(Me, new Pace { Speed = Speed.Fast, ClearByHand = false, CountAlong = true });

        // Assert
        PictureOf(Restored(room)).ShouldBe(PictureOf(room));
    }

    [TestMethod]
    public void KeptRoom_AfterAGame_ShouldKeepTheRulesThatWereChosenForTheNextOne()
    {
        // Arrange
        Room over = MomentsOf(RuleSet.House).Last().Cleared();
        Room room = over.Agree(Me, RuleSet.Published);

        // Assert
        Restored(room).Rules.ShouldBe(RuleSet.Published, "the old game would not fit them");
    }

    [TestMethod]
    public void KeptRoom_WithoutItsPerson_ShouldBeNothing() => KeptRoom.Of(Alone().Leave(Me), Me).ShouldBeNull();

    private static IEnumerable<RuleSet> RuleSets() => Examples.RuleSets();

    // Every state of a short game. Whatever may be said is said at random, also by somebody who is not asked.
    private static IEnumerable<Room> MomentsOf(RuleSet rules)
    {
        Random random = new(1);
        Room room = Alone().Agree(Me, rules with { Target = 1000 }).Deal(SomeDeal(), Carla);

        while (room.Game is { Winner: null } game)
        {
            yield return room;

            if (game.NeedsDeal)
            {
                yield return room.Cleared();

                room = room.Deal(Deal.Shuffled(random), Anna);
            }
            else
            {
                (Seat Seat, Answer Answer)[] possible =
                    [.. Seat.All.SelectMany(seat => game.Round.AllowedFor(seat).Select(answer => (seat, answer)))];
                (Seat asked, Answer answer) = possible[random.Next(possible.Length)];
                room = room.AnswerFor(asked, answer);
            }
        }

        yield return room;
    }

    private static Room Restored(Room room)
    {
        string kept = JsonSerializer.Serialize(KeptRoom.Of(room, Me), ApiJson.Options);

        return JsonSerializer.Deserialize<KeptRoom>(kept, ApiJson.Options)!.Restore(Me);
    }

    // What the person sees, everything the game consists of, and what the AIs know about the others.
    private static string PictureOf(Room room) =>
        JsonSerializer.Serialize(
            new { Screen = RoomScreenMapper.Map(room, Me, left: null), Kept = KeptRoom.Of(room, Me), room.Strangers },
            ApiJson.Options);
}
