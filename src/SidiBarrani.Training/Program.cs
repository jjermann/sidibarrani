using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Players.Networks;
using SidiBarrani.Training;

// How the AI learns the game, and how good it is. What stands behind it: docs/training.md.
const string Usage = """
    dotnet run -c Release --project src/SidiBarrani.Training -- <command>

      learn <name> <minutes> [option=value ...]   train a brain: a network for the bidding and one for the cards
          from=<brain>          go on from this one instead of from nothing
          only=bidding|cards    the other network stays as it is
          partners=<a>,<b>      earlier brains it also has to get along with
          against=<brain>       compare it with this one now and then
          and the numbers in LearningSettings: tables calls cards lesson kept repeats rate tries; width
      compare <one> <other> [deals]               let two brains play against each other at first sight
      duel <one> <other> <minutes> [published]    let two whole players play against each other: <brain>:<guesses>

    A brain is called by its name, or by two: <who bids>+<who plays the cards>. "app" is the one in the app.
    """;
const string InTheApp = "app";

string folder = Directory.CreateDirectory(Path.Combine("artifacts", "training")).FullName;
Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;
Console.OutputEncoding = Encoding.UTF8;

switch (args)
{
    case ["learn", string name, string minutes, .. string[] options]:
        Learn(name, Minutes(minutes), options.Select(option => option.Split('=')).ToDictionary(pair => pair[0], pair => pair[1]));
        break;

    case ["compare", string one, string other, .. string[] deals]:
        foreach ((string name, RuleSet rules) in new[] { ("house rules", RuleSet.House), ("published rules", RuleSet.Published) })
        {
            Standing standing = Arena.Compare(
                BrainOf(one).Copy(),
                BrainOf(other).Copy(),
                rules,
                deals.Length > 0 ? (int)Number(deals[0]) : 100_000);
            Write($"{name}: {one} against {other} {standing}");
        }

        break;

    case ["duel", string one, string other, string minutes, .. string[] rules]:
        Write($"{one} against {other}: {Duel.Between(
            PlayerOf(one),
            PlayerOf(other),
            rules.Contains("published") ? RuleSet.Published : RuleSet.House,
            Minutes(minutes))}");
        break;

    default:
        Console.WriteLine(Usage);
        break;
}

void Learn(string name, TimeSpan time, Dictionary<string, string> options)
{
    string[] known =
        ["from", "only", "partners", "against", "width", "tables", "calls", "cards", "lesson", "kept", "repeats", "rate", "tries"];

    if (options.Keys.Except(known).FirstOrDefault() is { } unknown)
    {
        throw new ArgumentException($"There is no option {unknown}.");
    }

    LearningSettings standard = new();
    LearningSettings settings = new()
    {
        LearnsBidding = Option("only", "") != "cards",
        LearnsCards = Option("only", "") != "bidding",
        Tables = (int)NumberFor("tables", standard.Tables),
        AsksAboutCalls = NumberFor("calls", standard.AsksAboutCalls),
        AsksAboutCards = NumberFor("cards", standard.AsksAboutCards),
        PerLesson = (int)NumberFor("lesson", standard.PerLesson),
        Kept = (int)NumberFor("kept", standard.Kept),
        Repeats = NumberFor("repeats", standard.Repeats),
        Rate = NumberFor("rate", standard.Rate),
        TriesAtFirst = NumberFor("tries", standard.TriesAtFirst),
    };
    string[] before = Option("from", "").Split('+', StringSplitOptions.RemoveEmptyEntries);
    Brain brain = new(
        before.Length > 0 && before[0] != "nothing" ? BiddingOf(before[0]) : LearningNetwork.ForBidding(),
        before.Length > 0 && before[^1] != "nothing" ? CardsOf(before[^1]) : LearningNetwork.ForCards((int)NumberFor("width", 128)));
    string[] partners = Option("partners", "").Split(',', StringSplitOptions.RemoveEmptyEntries);
    Brain? rival = options.TryGetValue("against", out string? against) ? BrainOf(against).Copy() : null;
    LearningCurve curve = new(name, against ?? "nobody");
    new Learner(brain, [.. partners.Select(partner => BrainOf(partner).Copy())], settings).Learn(time, report =>
    {
        Save(name, brain);
        Standing? standing = rival is null ? null : Arena.Compare(report.Brain, rival, RuleSet.House, deals: 8192);

        if (standing is not null)
        {
            curve.Add(report.Time.TotalMinutes, standing, Path.Combine(folder, $"{name}.html"));
        }

        Write($"{report}{(standing is null ? "" : $"  against {against} {standing}")}");
    });
    Save(name, brain);

    string Option(string key, string otherwise) => options.GetValueOrDefault(key, otherwise);

    double NumberFor(string key, double otherwise) => options.TryGetValue(key, out string? text) ? Number(text) : otherwise;
}

void Save(string name, Brain brain)
{
    brain.Bidding.Save(FileOf(name, "bidding"));
    brain.Cards.Save(FileOf(name, "cards"));
}

string FileOf(string name, string what) => Path.Combine(folder, $"{name}.{what}.network");

Network Saved(string name, string what) =>
    name != InTheApp ? Network.Read(File.OpenRead(FileOf(name, what))) : what == "bidding" ? AiPlayer.Bidding : AiPlayer.Cards;

LearningNetwork BiddingOf(string name) => LearningNetwork.Of(Saved(name, "bidding"));

LearningNetwork CardsOf(string name) => LearningNetwork.Of(Saved(name, "cards"));

Brain BrainOf(string text) => new(BiddingOf(text.Split('+')[0]), CardsOf(text.Split('+')[^1]));

Func<Random, IPlayer> PlayerOf(string text)
{
    string[] parts = text.Split(':');
    Network bidding = Saved(parts[0].Split('+')[0], "bidding");
    Network cards = Saved(parts[0].Split('+')[^1], "cards");
    AiSettings settings = new() { Guesses = parts.Length > 1 ? (int)Number(parts[1]) : AiSettings.Default.Guesses };

    return random => new ThinkingPlayer(bidding, cards, settings, longest: TimeSpan.FromMinutes(1), workers: 1, random);
}

static TimeSpan Minutes(string number) => TimeSpan.FromMinutes(Number(number));

static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

static void Write(string line) => Console.WriteLine(line);
