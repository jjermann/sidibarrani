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

// How the AI learns the game, and how good it is. What stands behind it: docs/ai.md.
const string Usage = """
    dotnet run -c Release --project src/SidiBarrani.Training -- <command>

      learn <name> <minutes> [option=value ...]   train a brain: a network for the bidding and one for the cards
          from=<brain>          go on from this one instead of from nothing
          only=bidding|cards    the other network stays as it is
          partners=<a>,<b>      earlier brains of its kind it also has to get along with
          strangers=<a>,<b>     others it has no agreements with, and it sees that: brains that have learned apart from it, or "plain"
          against=<brain>       compare it with this one now and then, as with a stranger if it is one of them
          and the numbers in LearningSettings: tables calls cards lesson kept repeats rate tries; width
      compare <one> <other> [deals] [option=value ...]    let two brains play against each other at first sight
      duel <one> <other> <minutes> [published] [option=value ...]    let two whole players play against each other: <brain>[:<guesses>]
          partner=<a>           each of the two sits opposite one of these, not opposite themselves
          strangers=<a>,<b>     those of them who have no agreements with the others, by the names they have in this command

    A brain is called by its name, or by two: <who bids>+<who plays the cards>. "app" is the one in the app. "plain" simply bids what the
    hand is worth and plays the cards like the app, or "plain+<who plays the cards>". It can sit at any table but not learn, and in a duel
    it thinks only about its cards. "nothing" is one who still has to learn: from=nothing+<brain> begins with a finished network for the
    cards.
    Learning pauses as long as there is a file artifacts/training/pause.
    """;
const string InTheApp = "app";
const string Person = "plain";

string folder = Directory.CreateDirectory(Path.Combine("artifacts", "training")).FullName;
Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;
Console.OutputEncoding = Encoding.UTF8;

// An option can stand anywhere, any other word has its place.
Dictionary<string, string> options =
    args.Where(word => word.Contains('=')).Select(option => option.Split('=')).ToDictionary(pair => pair[0], pair => pair[1]);

switch (args.Where(word => !word.Contains('=')).ToArray())
{
    case ["learn", string name, string minutes]:
        Learn(name, Minutes(minutes));
        break;

    case ["compare", string one, string other]:
        Compare(one, other, deals: 100_000);
        break;

    case ["compare", string one, string other, string deals]:
        Compare(one, other, (int)Number(deals));
        break;

    case ["duel", string one, string other, string minutes]:
        LetDuel(one, other, Minutes(minutes), RuleSet.House);
        break;

    case ["duel", string one, string other, string minutes, "published"]:
        LetDuel(one, other, Minutes(minutes), RuleSet.Published);
        break;

    default:
        Console.WriteLine(Usage);
        break;
}

void Compare(string one, string other, int deals)
{
    (IBrain first, IBrain second, IBrain? partner, IBrain[] strangers) = TableOf(one, other, BrainOf);

    foreach ((string name, RuleSet rules) in new[] { ("house rules", RuleSet.House), ("published rules", RuleSet.Published) })
    {
        Write($"{name}: {TitleOf(one, other)} {Arena.Compare(first, second, rules, deals, partner, strangers)}");
    }
}

void LetDuel(string one, string other, TimeSpan time, RuleSet rules)
{
    (PlayerMaker first, PlayerMaker second, PlayerMaker? partner, PlayerMaker[] strangers) = TableOf(one, other, PlayerOf);
    Write($"{TitleOf(one, other)} {Duel.Between(first, second, rules, time, partner, strangers)}");
}

// Who sits at the table of a match, and who of them is a stranger: the same whether they think or not.
(T One, T Other, T? Partner, T[] Strangers) TableOf<T>(string one, string other, Func<string, T> named)
    where T : class
{
    AllowOptions("partner", "strangers");
    string? partner = options.GetValueOrDefault("partner");
    Dictionary<string, T> all = new[] { one, other, partner }.OfType<string>().Distinct().ToDictionary(name => name, named);
    string[] strangers = Names("strangers");

    return strangers.Except(all.Keys).FirstOrDefault() is { } absent
        ? throw new ArgumentException($"{absent} does not sit at the table.")
        : (all[one], all[other], partner is null ? null : all[partner], [.. strangers.Select(stranger => all[stranger])]);
}

string TitleOf(string one, string other) =>
    $"{one} against {other}{(options.TryGetValue("partner", out string? partner) ? $", each with {partner}," : "")}";

void AllowOptions(params string[] known)
{
    if (options.Keys.Except(known).FirstOrDefault() is { } unknown)
    {
        throw new ArgumentException($"There is no option {unknown}.");
    }
}

string[] Names(string option) => options.GetValueOrDefault(option, "").Split(',', StringSplitOptions.RemoveEmptyEntries);

void Learn(string name, TimeSpan time)
{
    AllowOptions(
    [
        "from", "only", "partners", "strangers", "against", "width",
        "tables", "calls", "cards", "lesson", "kept", "repeats", "rate", "tries",
    ]);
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
    IBrain? rival = options.TryGetValue("against", out string? against) ? BrainOf(against) : null;
    LearningCurve curve = new(name, against ?? "nobody");
    Brain learned = new Learner(brain, Brains("partners"), Brains("strangers"), settings).Learn(time, IsPaused, report =>
    {
        Save(name, report.Brain);
        Standing? standing = rival is null ? null : Arena.Compare(
            report.Brain,
            rival,
            RuleSet.House,
            deals: 8192,
            strangers: Names("strangers").Contains(against) ? [rival] : []);

        if (standing is not null)
        {
            curve.Add(report.Time.TotalMinutes, standing, Path.Combine(folder, $"{name}.html"));
        }

        Write($"{report}{(standing is null ? "" : $"  against {against} {standing}")}");
    });
    Save(name, learned);

    string Option(string key, string otherwise) => options.GetValueOrDefault(key, otherwise);

    IReadOnlyList<IBrain> Brains(string key) => [.. Names(key).Select(BrainOf)];

    double NumberFor(string key, double otherwise) => options.TryGetValue(key, out string? text) ? Number(text) : otherwise;
}

// For a game on the same computer: as long as the file is there, nobody learns, and the time does not count.
bool IsPaused() => File.Exists(Path.Combine(folder, "pause"));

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

// Somebody who plays and does not learn.
IBrain BrainOf(string text)
{
    (string bids, string plays) = BothOf(text);

    return bids == Person ? new PlainPerson(BrainOf($"{InTheApp}+{plays}")) : new Brain(BiddingOf(bids), CardsOf(plays)).Copy();
}

// Somebody who plays as in the app, with the guesses of the app or with others.
PlayerMaker PlayerOf(string text)
{
    string[] parts = text.Split(':');
    (string bids, string plays) = BothOf(parts[0]);
    bool isPerson = bids == Person;
    Network bidding = Saved(isPerson ? InTheApp : bids, "bidding");
    Network cards = Saved(plays, "cards");
    AiSettings settings = new() { Guesses = parts.Length > 1 ? (int)Number(parts[1]) : AiSettings.Default.Guesses };

    return (strangers, random) =>
    {
        ThinkingPlayer player = new(bidding, cards, settings, strangers, longest: TimeSpan.FromMinutes(1), new Workers(1), random);

        return isPerson ? new PlainPlayer(player) : player;
    };
}

// A person leaves the cards to somebody who has learned them.
static (string Bids, string Plays) BothOf(string text) =>
    text.Split('+') is [string bids, string plays] ? (bids, plays) : (text, text == Person ? InTheApp : text);

static TimeSpan Minutes(string number) => TimeSpan.FromMinutes(Number(number));

static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

static void Write(string line) => Console.WriteLine(line);
