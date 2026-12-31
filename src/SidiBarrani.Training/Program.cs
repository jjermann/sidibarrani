using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using SidiBarrani.Game.Rooms;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;
using SidiBarrani.Players.Networks;
using SidiBarrani.Training;

// How the AI learns to bid. What the steps are for and what came of them: docs/training.md.
const string Usage = """
    dotnet run -c Release --project src/SidiBarrani.Training -- <command>

      deals <minutes>                      finish deals to practise on; adds to those there are
      stand-in <minutes>                   learn to bid like the search, the first partner of every training
      learn <name> <minutes> [partners]    train a network with the stand-in and earlier networks as partners
      compare <one> <other> [deals]        let two players meet on the same cards: a network by its name, or a level of the
                                           app: Strong, Good, Beginner; "search" is Strong without a network
    """;
const string StandInName = "stand-in";
const int Width = 384;

string folder = Directory.CreateDirectory(Path.Combine("artifacts", "training")).FullName;
string dealsFile = Path.Combine(folder, "deals.bin");
Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;

switch (args)
{
    case ["deals", string minutes]:
        using (CancellationTokenSource time = new(Minutes(minutes)))
        {
            Console.WriteLine($"{FinishedDeals.Produce(dealsFile, time.Token):N0} deals finished, {FinishedDeals.Read(dealsFile).Count:N0} in all.");
        }

        break;

    case [StandInName, string minutes]:
        StandIn.Train(FileOf(StandInName), Minutes(minutes));
        break;

    case ["learn", string name, string minutes, .. string[] partners]:
        using (LearningNetwork network = LearningNetwork.New(Width))
        {
            List<Partner> all = [.. partners.Prepend(StandInName).Select(partner => new Partner(LearningNetwork.Load(FileOf(partner)), partner == StandInName))];
            LearningCurve curve = new(name);
            string page = Path.Combine(folder, $"{name}.html");
            Console.WriteLine($"Watch it learn: {page}");
            new Learner(FinishedDeals.Read(dealsFile), network, all).Learn(Minutes(minutes), (progress, line) =>
            {
                network.Save(FileOf(name));
                curve.Add(progress, page);
                Console.WriteLine(line);
            });
            network.Save(FileOf(name));
        }

        break;

    case ["compare", string one, string other, .. string[] deals]:
        foreach ((string name, RuleSet rules) in new[] { ("house rules", RuleSet.House), ("published rules", RuleSet.Published) })
        {
            (double difference, double margin) = Arena.Compare(rules, deals is [string number] ? int.Parse(number, CultureInfo.InvariantCulture) : 1000, PlayerOf(one), PlayerOf(other));
            Console.WriteLine($"{name}: {one} writes {difference:+0.0;-0.0} ± {margin:0.0} tens more per round than {other}");
        }

        break;

    default:
        Console.WriteLine(Usage);
        break;
}

string FileOf(string name) => Path.Combine(folder, $"{name}.network");

static TimeSpan Minutes(string number) => TimeSpan.FromMinutes(double.Parse(number, CultureInfo.InvariantCulture));

Func<Random, IPlayer> PlayerOf(string name)
{
    if (name == "search")
    {
        return random => new SearchPlayer(AiSettings.Default, random);
    }

    if (Enum.TryParse(name, out AiLevel level))
    {
        return random => AiPlayer.For(level.Settings, random);
    }

    Network network = Network.Read(File.OpenRead(FileOf(name)));

    return random => new TrainedPlayer(network, new SearchPlayer(AiSettings.Default, random));
}
