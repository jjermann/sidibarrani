using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;

namespace SidiBarrani.Training;

/// <summary>
/// Learns to bid by bidding: thousands of tables bid at the same time, always on new deals. Whatever the learner says, it also finds out
/// what another call would have brought on the same deal, and learns from the difference.
/// </summary>
/// <param name="network">The learner.</param>
/// <param name="partners">Earlier networks who sit at most of the tables. A network that only meets itself becomes good at nothing
/// else.</param>
/// <param name="rival">The network it is compared with now and then.</param>
public sealed class Learner(LearningNetwork network, IReadOnlyList<LearningNetwork> partners, LearningNetwork rival)
{
    private const int Halls = 3;
    private const int TablesPerHall = 4096;
    private const int MemoriesPerLesson = 200_000;
    private const int Reports = 20;
    private const int RoundsPerReport = 8192;

    private LearningNetwork Network { get; } = network;

    // Bids as the network did before the present lesson.
    private LearningNetwork Bidding { get; } = network.Copy();

    private IReadOnlyList<LearningNetwork> Partners { get; } = partners;

    private LearningNetwork Rival { get; } = rival;

    /// <summary>Learns until time is up, and tells every twentieth of it how good it is.</summary>
    public void Learn(TimeSpan time, Action<Report> tell)
    {
        PracticeHall[] halls = [.. Enumerable.Range(0, Halls).Select(_ => new PracticeHall(TablesPerHall, NewRound, isLearning: true))];
        Stopwatch clock = Stopwatch.StartNew();
        long rounds = 0;
        int reports = 0;
        List<Memory> bid = Bid(halls, curiosity: 1);

        while (clock.Elapsed < time)
        {
            double progress = clock.Elapsed / time;
            Network.LearningRate = progress < 0.6 ? 1e-3 : progress < 0.85 ? 3e-4 : 6e-5;
            Bidding.Follow(Network);
            Task<List<Memory>> next = Task.Run(() => Bid(halls, Math.Max(0.02, 0.5 - (4 * progress))));
            Memory[] memories = [.. bid];
            Random.Shared.Shuffle(memories);
            Lesson lesson = Network.Learn(memories);
            bid = next.Result;
            rounds += halls.Sum(hall => hall.Finished.Count);
            Array.ForEach(halls, hall => hall.Finished.Clear());

            if (progress * Reports >= reports)
            {
                reports++;
                Bidding.Follow(Network);
                tell(new Report(clock.Elapsed.TotalMinutes, rounds, lesson, Arena.Compare(Bidding, Rival, RuleSet.House, RoundsPerReport)));
            }
        }
    }

    // While one hall waits for the graphics card the others keep the processor busy.
    private List<Memory> Bid(PracticeHall[] halls, double curiosity)
    {
        List<Memory> memories = [];
        Parallel.ForEach(halls, hall =>
        {
            List<Memory> own = [];

            while (own.Count < MemoriesPerLesson / Halls)
            {
                own.AddRange(hall.Step(
                    (who, sights) => (who == PracticeRound.Learner ? Bidding : Partners[who]).Values(sights),
                    curiosity));
            }

            lock (memories)
            {
                memories.AddRange(own);
            }
        });

        return memories;
    }

    // Any score can come up, so that the end of a game is practised as much as its beginning.
    private (RuleSet Rules, TeamPoints Score, int[] Seats) NewRound(Random random)
    {
        RuleSet rules = SomeRules.Pick(random);
        int target = Scoring.Written(rules, rules.Target);
        TeamPoints score = random.Next(3) == 0 ? default : new TeamPoints(random.Next(target), random.Next(target));

        return (rules, score, SeatPlan(random));
    }

    private int[] SeatPlan(Random random)
    {
        const int Me = PracticeRound.Learner;

        if (Partners.Count == 0)
        {
            return [Me, Me, Me, Me];
        }

        int partner = random.Next(Partners.Count);
        int side = random.Next(2);

        return random.Next(10) switch
        {
            < 4 => [Me, Me, Me, Me],
            < 7 => side == 0 ? [Me, partner, Me, partner] : [partner, Me, partner, Me],
            _ => side == 0 ? [Me, Me, partner, partner] : [partner, partner, Me, Me],
        };
    }
}

/// <summary>What a training has come to.</summary>
public sealed record Report(double Minutes, long Rounds, Lesson Lesson, Standing Standing);
