using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using SidiBarrani.Game.Games;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players.Networks;

namespace SidiBarrani.Training;

/// <summary>Somebody to practise with: an earlier network, which takes its best answer, or a stand-in for the search.</summary>
public sealed record Partner(LearningNetwork Network, bool IsStandIn);

/// <summary>
/// Learns to bid by bidding (Deep Monte Carlo): thousands of rounds at once on finished deals, then every answer is compared
/// with what came of it. A network that only meets itself becomes good at nothing else, so most tables have partners.
/// </summary>
public sealed class Learner(FinishedDeals deals, LearningNetwork network, IReadOnlyList<Partner> partners)
{
    private const int TablesAtOnce = 4096;
    private const int OneOddAnswerOfPartnersIn = 20;
    private const float TensPerUnit = 20;
    private const int Myself = -1;

    private FinishedDeals Deals { get; } = deals;

    private LearningNetwork Network { get; } = network;

    private IReadOnlyList<Partner> Partners { get; } = partners;

    /// <summary>Learns until time is up, and tells every twentieth of it how good it is.</summary>
    public void Learn(TimeSpan time, Action<Progress, string> report)
    {
        Stopwatch clock = Stopwatch.StartNew();
        long rounds = 0;
        int reports = 0;

        while (clock.Elapsed < time)
        {
            double progress = clock.Elapsed / time;
            Network.LearningRate = progress < 0.6 ? 5e-4 : progress < 0.85 ? 2e-4 : 5e-5;
            Table[] tables = Practise(() => (SomeRules.Pick(Random.Shared), SeatPlan(Random.Shared)), curiosity: Math.Max(0.02, 0.3 - (0.45 * progress)));
            List<Memory> memories = [.. tables.SelectMany(table => table.Memories)];
            float distance = Network.Learn(
                [.. memories.SelectMany(memory => memory.Sight)],
                [.. memories.Select(memory => (long)memory.Answer.Number)],
                [.. tables.SelectMany(table => table.Results())]);
            rounds += tables.Length;

            if (progress * 20 >= reports)
            {
                reports++;
                Progress now = Measure(clock.Elapsed.TotalMinutes);
                report(now, $"{now.Minutes,5:0.0} min  {rounds,12:N0} rounds  off by {Math.Sqrt(distance) * TensPerUnit,4:0.0} tens  "
                    + $"against the stand-in {now.TensPerRound,5:+0.0;-0.0}  bids made {now.BidsMade,3:0} %  Sidis right {now.SidisRight,3:0} %");
            }
        }
    }

    // A pair of the own network against a pair of the first partner, the stand-in, without trying anything out.
    private Progress Measure(double minutes)
    {
        Table[] tables = Practise(() => (RuleSet.House, Random.Shared.Next(2) == 0 ? [Myself, 0, Myself, 0] : [0, Myself, 0, Myself]), curiosity: 0);
        List<(bool IsOwnBid, bool IsMade, bool IsDoubled, float Tens)> rounds =
            [.. tables.Where(table => table.Practice.Game.Round.Bidding.Highest is not null).Select(table =>
            {
                Bidding bidding = table.Practice.Game.Round.Bidding;
                float first = table.Practice.Difference();
                bool isOwnBid = table.WhoSitsAt(bidding.HighestBy) == Myself;
                float bidders = bidding.HighestBy.Team == Team.First ? first : -first;

                return (isOwnBid, bidders > 0, bidding.Doubled != Doubling.None, isOwnBid ? bidders : -bidders);
            })];

        return new Progress(
            minutes,
            rounds.Average(round => round.Tens),
            Percent(rounds.Where(round => round.IsOwnBid).Select(round => round.IsMade)),
            Percent(rounds.Where(round => !round.IsOwnBid && round.IsDoubled).Select(round => !round.IsMade)));

        static double Percent(IEnumerable<bool> cases) => 100 * cases.Select(isSo => isSo ? 1.0 : 0).DefaultIfEmpty().Average();
    }

    private Table[] Practise(Func<(RuleSet Rules, int[] Seats)> plan, double curiosity)
    {
        Table[] tables = new Table[TablesAtOnce];
        Parallel.For(0, tables.Length, i =>
        {
            (RuleSet rules, int[] seats) = plan();
            tables[i] = new Table(new PracticeTable(Deals, rules, Random.Shared), seats);
        });
        List<Table> open = [.. tables];

        while (open.Count > 0)
        {
            Parallel.ForEach(open, table => table.Look());

            foreach (IGrouping<int, Table> asked in open.GroupBy(table => table.WhoIsAsked))
            {
                Table[] waiting = [.. asked];
                LearningNetwork network = asked.Key == Myself ? Network : Partners[asked.Key].Network;
                float[] values = network.Values([.. waiting.SelectMany(table => table.Sight)]);

                Parallel.For(0, waiting.Length, i =>
                {
                    ReadOnlySpan<float> own = values.AsSpan(i * Answer.Count, Answer.Count);
                    waiting[i].Say(asked.Key == Myself ? OwnAnswer(waiting[i].View, own, curiosity) : AnswerOf(Partners[asked.Key], waiting[i].View, own));
                });
            }

            open.RemoveAll(table => table.Practice.IsOver);
        }

        return tables;
    }

    private static Answer OwnAnswer(GameView view, ReadOnlySpan<float> values, double curiosity) =>
        Random.Shared.NextDouble() < curiosity ? Explorer.Any(view, Random.Shared) : Explorer.Best(view, values);

    private static Answer AnswerOf(Partner partner, GameView view, ReadOnlySpan<float> values) =>
        Random.Shared.Next(OneOddAnswerOfPartnersIn) == 0 ? Explorer.Any(view, Random.Shared)
        : partner.IsStandIn ? Explorer.Likely(view, values, Random.Shared)
        : Explorer.Best(view, values);

    // Four times the own network; a pair of it against a pair of partners; or one of each together, on both sides.
    private int[] SeatPlan(Random random)
    {
        int partner = Partners.Count == 0 ? Myself : random.Next(Partners.Count);
        int side = random.Next(2);

        return random.Next(10) switch
        {
            < 3 => [Myself, Myself, Myself, Myself],
            < 7 => side == 0 ? [Myself, partner, Myself, partner] : [partner, Myself, partner, Myself],
            _ => side == 0 ? [Myself, Myself, partner, partner] : [partner, partner, Myself, Myself],
        };
    }

    private sealed record Memory(float[] Sight, Answer Answer, Seat Seat);

    /// <summary>One practice table with who sits there, and what the own network saw and said.</summary>
    private sealed class Table(PracticeTable practice, int[] plan)
    {
        public PracticeTable Practice { get; } = practice;

        public List<Memory> Memories { get; } = [];

        public GameView View { get; private set; } = null!;

        public float[] Sight { get; private set; } = [];

        public int WhoIsAsked => WhoSitsAt(Practice.Asked);

        public int WhoSitsAt(Seat seat) => plan[seat.Number];

        public void Look()
        {
            View = Practice.View;
            Sight = BiddingSight.Of(View);
        }

        public void Say(Answer answer)
        {
            if (WhoIsAsked == Myself)
            {
                Memories.Add(new Memory(Sight, answer, Practice.Asked));
            }

            Practice.Say(answer);
        }

        /// <summary>What came of each answer, seen from whoever gave it.</summary>
        public IEnumerable<float> Results()
        {
            float difference = Practice.Difference() / TensPerUnit;

            return Memories.Select(memory => memory.Seat.Team == Team.First ? difference : -difference);
        }
    }
}
