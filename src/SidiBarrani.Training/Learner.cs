using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Game.Rules;
using SidiBarrani.Players;

namespace SidiBarrani.Training;

/// <summary>
/// Learns the game by playing it: thousands of tables bid and play at the same time, always on new deals. Of some choices the learner finds
/// out what several answers bring on the same deal, everybody going on as well as they can by then, and learns from the differences.
/// </summary>
/// <param name="brain">The learner.</param>
/// <param name="partners">Earlier ones who sit at many of the tables. Whoever only meets themselves becomes good at nothing else.</param>
/// <param name="settings">What it learns, and how.</param>
public sealed class Learner(Brain brain, IReadOnlyList<Brain> partners, LearningSettings settings)
{
    private const int Halls = 3;
    private const int Reports = 20;

    private Brain Brain { get; } = brain;

    // Plays as the brain did before the present lesson.
    private Brain Playing { get; } = brain.Copy();

    private IReadOnlyList<Brain> Partners { get; } = partners;

    private LearningSettings Settings { get; } = settings;

    /// <summary>Learns until time is up, and tells every twentieth of it how it goes.</summary>
    public void Learn(TimeSpan time, Action<Report> tell)
    {
        PracticeHall[] halls =
            [.. Enumerable.Range(0, Halls).Select(_ => new PracticeHall(Settings.Tables, () => NewRound(Random.Shared)))];
        Recollection calls = new(Settings.Kept);
        Recollection cards = new(Settings.Kept);
        Stopwatch clock = Stopwatch.StartNew();
        long rounds = 0;
        int reports = 0;
        Play(halls, CuriosityAt(0), calls, cards);

        while (clock.Elapsed < time)
        {
            double progress = clock.Elapsed / time;
            Brain.Bidding.LearningRate = RateAt(progress);
            Brain.Cards.LearningRate = RateAt(progress);
            Playing.Follow(Brain);
            Memory[] aboutCalls = calls.Some(Settings.Repeats);
            Memory[] aboutCards = cards.Some(Settings.Repeats);
            Task next = Task.Run(() => Play(halls, CuriosityAt(progress), calls, cards));
            Lesson? inBidding = aboutCalls.Length > 0 ? Brain.Bidding.Learn(aboutCalls) : null;
            Lesson? inCards = aboutCards.Length > 0 ? Brain.Cards.Learn(aboutCards) : null;
            next.Wait();
            rounds += halls.Sum(hall => hall.Finished.Count);
            Array.ForEach(halls, hall => hall.Finished.Clear());

            if (progress * Reports >= reports)
            {
                reports++;
                Playing.Follow(Brain);
                tell(new Report(
                    clock.Elapsed,
                    rounds,
                    calls.Total,
                    cards.Total,
                    inBidding,
                    inCards,
                    Playing));
            }
        }
    }

    // First large steps, later small ones.
    private double RateAt(double progress) => Settings.Rate * (progress < 0.6 ? 1 : progress < 0.85 ? 0.3 : 0.06);

    // Whoever begins from nothing has to try a lot; later just enough to know what to do with somebody else's mistakes.
    private Curiosity CuriosityAt(double progress) => new(
        Tries: Math.Max(0.05, Settings.TriesAtFirst - (4 * progress)),
        AsksAboutCalls: Settings.LearnsBidding ? Settings.AsksAboutCalls : 0,
        AsksAboutCards: Settings.LearnsCards ? Settings.AsksAboutCards : 0);

    // While one hall waits for the graphics card the others keep the processor busy.
    private void Play(PracticeHall[] halls, Curiosity curiosity, Recollection calls, Recollection cards) =>
        Parallel.ForEach(halls, hall =>
        {
            List<Memory> own = [];

            while (own.Count < Settings.PerLesson / Halls)
            {
                own.AddRange(hall.Step(who => who == PracticeRound.Learner ? Playing : Partners[who], curiosity));
            }

            calls.Add(own.Where(memory => !memory.IsAboutCards));
            cards.Add(own.Where(memory => memory.IsAboutCards));
        });

    // Any score can come up, so that the end of a game is practised as much as its beginning.
    private PracticeRound NewRound(Random random)
    {
        RuleSet rules = SomeRules.Pick(random);
        int target = Scoring.Written(rules, rules.Target);
        TeamPoints score = random.Next(3) == 0 ? default : new TeamPoints(random.Next(target), random.Next(target));

        return new PracticeRound(
            new Playout(rules, score, new Seat(random.Next(Seat.Count)), Deal.Shuffled(random).Hands),
            SeatPlan(random));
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

    /// <summary>What the learner has asked lately. An answer that took a whole round to find out is worth more than one look.</summary>
    private sealed class Recollection(int most)
    {
        private readonly List<Memory> memories = [];
        private int added;

        public long Total { get; private set; }

        public void Add(IEnumerable<Memory> news)
        {
            lock (memories)
            {
                int before = memories.Count;
                memories.AddRange(news);
                added += memories.Count - before;
                Total += memories.Count - before;
                memories.RemoveRange(0, Math.Max(0, memories.Count - most));
            }
        }

        /// <summary>As many as came since the last time, so many times over, and enough for a lesson.</summary>
        public Memory[] Some(double repeats)
        {
            lock (memories)
            {
                int count = added == 0 ? 0 : Math.Max(LearningNetwork.Batch, (int)(added * repeats));
                added = 0;

                return count == 0 ? [] : Random.Shared.GetItems(CollectionsMarshal.AsSpan(memories), count);
            }
        }
    }
}
