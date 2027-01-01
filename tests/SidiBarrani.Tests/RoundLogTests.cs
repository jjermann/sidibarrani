using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Extensions.Time.Testing;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Server.Rooms;
using static SidiBarrani.Tests.Examples;

namespace SidiBarrani.Tests;

[TestClass]
public sealed class RoundLogTests
{
    private DirectoryInfo Folder { get; } = Directory.CreateTempSubdirectory("sidibarrani");

    [TestCleanup]
    public void RemoveFolder() => Folder.Delete(recursive: true);

    [TestMethod]
    public void Note_WhenARoundEnds_ShouldKeepAllItTakesToPlayItAgain()
    {
        // Arrange: the last of 36 cards ends the round, putting the trick away changes nothing any more
        RoundLog log = new(Folder.FullName, new FakeTimeProvider());
        Room before = Running().AfterBidding().AfterCards(35);
        Room after = before.AfterCards(1);

        // Act
        log.Note(before.AfterCards(0), before);
        log.Note(before, after);
        log.Note(after, after.Cleared());

        // Assert
        string text = File.ReadAllLines(Folder.GetFiles().ShouldHaveSingleItem().FullName).ShouldHaveSingleItem();
        JsonElement line = JsonElement.Parse(text);
        text.ShouldNotContain("Anna");
        line.GetProperty("ais").EnumerateArray().Select(ai => ai.ValueKind == JsonValueKind.Null).ShouldBe([true, true, false, false]);
        Repeated(line.GetProperty("round"), after).ShouldBe(after.Game!.Round.Result);
    }

    private static RoundResult? Repeated(JsonElement kept, Room room)
    {
        Deal deal = Deal.FromPack([.. kept.GetProperty("hands").EnumerateArray().SelectMany(hand => new CardSet(hand.GetUInt64()).ToList())]);
        Round start = Round.Start(room.Rules, deal, new Seat(kept.GetProperty("opener").GetInt32()));

        return kept.GetProperty("steps").EnumerateArray()
            .Aggregate(start, (round, step) => round.With(new Seat(step[0].GetInt32()), new Answer(step[1].GetInt32())))
            .Result;
    }
}
