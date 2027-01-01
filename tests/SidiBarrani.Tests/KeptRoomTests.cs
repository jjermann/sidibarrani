using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Offline;
using SidiBarrani.Players;
using SidiBarrani.Server.Http;
using SidiBarrani.Server.Rooms;
using SidiBarrani.Server.Screens;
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
        Room[] moments = [.. MomentsOf(Alone(), rules)];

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
        Room over = MomentsOf(Alone(), RuleSet.House).Last().Cleared();
        Room room = over.Agree(Me, RuleSet.Published);

        // Assert
        Restored(room).Rules.ShouldBe(RuleSet.Published, "the old game would not fit them");
    }

    [TestMethod]
    public void KeptRoom_WithoutItsPerson_ShouldBeNothing() => KeptRoom.Of(Alone().Leave(Me), Me).ShouldBeNull();

    [TestMethod]
    public void Ais_OfAKeptTable_ShouldStillBeCalledTheSame()
    {
        // Only the code is kept, and the names follow from it: in another order everybody would be called something else in the middle of a
        // game.
        Room room = Room.Open("7RMR97", Me, name: "", isShared: false, isListed: false);

        new[] { Beat, Carla, Dario }.Select(room.AiNameOf).ShouldBe(["Vreni", "Köbi", "Trudi"], "as in the first published version");
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(1)]
    [DataRow(2)]
    [DataRow(3)]
    public void FirstKeptRoom_WhereverItsPersonSat_ShouldBeTheSameTableToThem(int seat)
    {
        // Arrange: the first version let its person sit anywhere, as a table among friends still does
        AiLevel[] levels = [AiLevel.Beginner, AiLevel.Good, AiLevel.Strong, AiLevel.Good];
        Room table = Room.Open("ABC234", Friend, "Beat", isShared: true, isListed: false)
            .Leave(Friend)
            .Sit(Me, "Anna", new Seat(seat))
            .ChangeLevels(Me, levels);

        foreach (Room room in MomentsOf(table, RuleSet.House))
        {
            FirstKeptRoom kept = new()
            {
                Code = room.Code,
                Name = "Anna",
                Seat = new Seat(seat),
                Rules = room.Rules,
                Pace = room.Pace,
                Ais = [.. levels.Select((level, number) => number == seat ? null : new FirstKeptAi(level.Settings, "Vreni"))],
                Rounds = KeptRoom.Of(room, Me)!.Rounds,
                IsTrickCleared = !room.HasFullTrick,
                IsReady = false,
            };

            // Act
            Room today = kept.Today.Restore(Me);

            // Assert: only the AIs may be called something else, because their names now follow from the code
            today.SeatOf(Me).ShouldBe(Anna);
            SeenFromTheirSeat(today).ShouldBe(SeenFromTheirSeat(room));
        }
    }

    private static IEnumerable<RuleSet> RuleSets() => Examples.RuleSets();

    // Every state of a short game at this table. Whatever may be said is said at random, also by somebody who is not asked.
    private static IEnumerable<Room> MomentsOf(Room table, RuleSet rules)
    {
        Random random = new(1);
        Room room = table.Agree(Me, rules with { Target = 1000 }).Deal(SomeDeal(), Carla);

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

    // The table and the three others around it, without the numbers of the seats.
    private static string SeenFromTheirSeat(Room room)
    {
        RoomScreen screen = RoomScreenMapper.Map(room, Me, left: null);

        return JsonSerializer.Serialize(
            new
            {
                screen.Table,
                Others = screen.Seats.Skip(1)
                    .Select(seat => new { seat.Place, seat.Level, seat.IsAsked, seat.LastCall, seat.LastBid, seat.PlaysFirst }),
            },
            ApiJson.Options);
    }
}
