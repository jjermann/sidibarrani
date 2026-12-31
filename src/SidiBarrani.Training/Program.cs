using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using SidiBarrani.Game.Rooms;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Training;

// How the AI learns to bid, and how good it is. What stands behind it: docs/training.md.
const string Usage = """
    dotnet run -c Release --project src/SidiBarrani.Training -- <command>

      learn <name> <minutes> [partners]   train a network from nothing; partners are earlier networks it also has to get along with
      compare <one> <other>               let two networks bid against each other on the same rules
      situations <cards> <minutes>        collect situations with so many cards in hand and the best card if all hands lay open
      cards <guesses>                     how much the AI loses in these situations when it thinks with so many guesses

    A network is called by its name; "app" is the one in the app.
    """;
const string InTheApp = "app";
const int RoundsToCompare = 200_000;

string folder = Directory.CreateDirectory(Path.Combine("artifacts", "training")).FullName;
string situations = Path.Combine(folder, "situations.txt");
Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;

switch (args)
{
    case ["learn", string name, string minutes, .. string[] partners]:
        using (LearningNetwork network = LearningNetwork.New())
        {
            LearningCurve curve = new(name);
            string page = Path.Combine(folder, $"{name}.html");
            Console.WriteLine($"Watch it learn: {page}");
            new Learner(network, [.. partners.Select(NetworkOf)], NetworkOf(InTheApp)).Learn(Minutes(minutes), report =>
            {
                network.Save(FileOf(name));
                curve.Add(report.Minutes, report.Standing, page);
                Console.WriteLine(LineOf(report));
            });
            network.Save(FileOf(name));
        }

        break;

    case ["compare", string one, string other]:
        foreach ((string name, RuleSet rules) in new[] { ("house rules", RuleSet.House), ("published rules", RuleSet.Published) })
        {
            Standing standing = Arena.Compare(NetworkOf(one), NetworkOf(other), rules, RoundsToCompare);
            Console.WriteLine($"{name}: {one} writes {standing.Tens:+0.0;-0.0} ± {standing.Margin:0.0} tens more per round than {other}, makes {standing.BidsMade:0} % of its bids, {standing.SidisRight:0} % of its Sidis are right");
        }

        break;

    case ["situations", string cards, string minutes]:
        using (CancellationTokenSource time = new(Minutes(minutes)))
        {
            Yardstick.Make(situations, int.Parse(cards, CultureInfo.InvariantCulture), time.Token);
        }

        break;

    case ["cards", string guesses]:
        AiSettings settings = new() { Guesses = int.Parse(guesses, CultureInfo.InvariantCulture) };
        Console.WriteLine($"{Yardstick.Read(situations).LossOf(() => AiPlayer.For(settings, new Random(), workers: 1)):0.00} card points lost with every card");
        break;

    default:
        Console.WriteLine(Usage);
        break;
}

string FileOf(string name) => Path.Combine(folder, $"{name}.network");

LearningNetwork NetworkOf(string name) => (name == InTheApp ? LearningNetwork.Of(AiPlayer.Bidding) : LearningNetwork.Load(FileOf(name))).Copy();

static TimeSpan Minutes(string number) => TimeSpan.FromMinutes(double.Parse(number, CultureInfo.InvariantCulture));

static string LineOf(Report report) => string.Create(
    CultureInfo.InvariantCulture,
    $"{report.Minutes,5:0.0} min  {report.Rounds,12:N0} rounds  off by {report.Lesson.Gains:0.00}, differences {report.Lesson.Differences:0.00}, holders {report.Lesson.Holders:0.000}  against the app {report.Standing.Tens,5:+0.0;-0.0} ± {report.Standing.Margin:0.0} tens  bids made {report.Standing.BidsMade,3:0} %  Sidis right {report.Standing.SidisRight,3:0} %");
