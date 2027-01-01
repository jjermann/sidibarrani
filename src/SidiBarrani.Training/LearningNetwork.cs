using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using SidiBarrani.Game.Cards;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players.Networks;
using TorchSharp;
using TorchSharp.Modules;
using static TorchSharp.torch;

namespace SidiBarrani.Training;

/// <summary>
/// The learning side of a <see cref="Network"/>: the same layers, in the library that can improve them. Everything about TorchSharp is
/// in this class. It computes on the graphics card if there is one.
/// </summary>
public sealed class LearningNetwork : IDisposable
{
    private const int Suits = 4;
    private const int Width = 256;
    private const int Exchanges = 1;
    // A lesson costs the graphics card hardly more with many memories than with few.
    public const int Batch = 16_384;
    private const double WeightOfHolders = 0.1;
    private const int MostAnswers = Card.RanksPerSuit;
    private const float NeverPlayed = -1000;
    private const double SmallAtFirst = 0.1;
    private const double DoubtPerHeight = 0.08;

    // The numbers between the four other calls and the first bid, which mean nothing.
    private const int Gap = 24;

    private static readonly Device Processor = FirstCard();

    private readonly Shape shape;
    private readonly EmbeddingBag suit;
    private readonly EmbeddingBag table;
    private readonly IReadOnlyList<Linear> exchanges;
    private readonly Linear lastOfSuit;
    private readonly Linear lastOfTable;
    private readonly nn.Module[] modules;
    private readonly IReadOnlyList<Parameter> parameters;
    private readonly AdamW optimizer;

    private LearningNetwork(Shape shape, ScalarType precision = ScalarType.Float32)
    {
        this.shape = shape;
        int width = shape.Width;
        int exchangeCount = shape.Exchanges;
        suit = nn.EmbeddingBag(shape.MarksOfSuit, width, mode: EmbeddingBagMode.Sum);
        table = nn.EmbeddingBag(shape.MarksOfTable, width, mode: EmbeddingBagMode.Sum);
        exchanges =
        [
            .. Enumerable.Range(0, exchangeCount)
                .SelectMany(_ => new[] { nn.Linear(width, width), nn.Linear(2 * width, width), nn.Linear(2 * width, width) })
        ];
        lastOfSuit = nn.Linear(width, shape.SaysOfSuit);
        lastOfTable = nn.Linear(width, shape.SaysOfTable);

        using (no_grad())
        {
            suit.weight!.mul_(SmallAtFirst);
            table.weight!.mul_(SmallAtFirst);
            lastOfSuit.weight.mul_(SmallAtFirst);
            lastOfTable.weight.mul_(SmallAtFirst);

            // Whoever has never practised with strangers plays with them as with everybody else.
            table.weight!.narrow(0, Sight.Strangers, Seat.Count - 1).zero_();

            // Before anything is learned the higher bid looks worse; otherwise every absurd one would look better than an honest small
            // loss.
            if (!shape.IsForCards)
            {
                Tensor doubts = arange(Network.Heights, ScalarType.Float32) * -DoubtPerHeight;
                lastOfSuit.bias!.narrow(0, 0, Network.Heights).copy_(doubts);
                lastOfTable.bias!.narrow(0, Network.OtherCalls, 2 * Network.Heights).copy_(cat([doubts, doubts]));
            }
        }

        modules = [suit, table, .. exchanges, lastOfSuit, lastOfTable];
        Array.ForEach(modules, module => module.to(Processor, precision));
        parameters = [.. modules.SelectMany(module => module.parameters())];
        optimizer = optim.AdamW(parameters, weight_decay: 0);
    }

    public double LearningRate
    {
        set
        {
            foreach (AdamW.ParamGroup group in optimizer.ParamGroups.Cast<AdamW.ParamGroup>())
            {
                group.LearningRate = value;
            }
        }
    }

    public static LearningNetwork ForBidding() =>
        new(new Shape(Sight.OfSuit, Sight.OfTable, Network.OfSuit, Network.OfTable, Width, Exchanges));

    public static LearningNetwork ForCards(int width) => new(new Shape(
        Sight.OfSuitInTricks,
        Sight.OfTableInTricks,
        Network.OfSuitInTricks,
        Network.OfTableInTricks,
        width,
        Exchanges));

    public static LearningNetwork Of(Network saved)
    {
        LearningNetwork network = new(new Shape(
            saved.Suit.Inputs,
            saved.Table.Inputs,
            saved.LastOfSuit.Outputs,
            saved.LastOfTable.Outputs,
            saved.Width,
            saved.Exchanges.Count));
        using IDisposable forgets = no_grad();
        network.suit.weight!.copy_(tensor(saved.Suit.Weights, [saved.Suit.Inputs, saved.Suit.Outputs]));
        network.table.weight!.copy_(tensor(saved.Table.Weights, [saved.Table.Inputs, saved.Table.Outputs]));
        IEnumerable<NetworkLayer> layers =
            saved.Exchanges.SelectMany(exchange => new[] { exchange.Own, exchange.ToSuits, exchange.ToTable });

        foreach ((NetworkLayer layer, Linear linear) in layers.Append(saved.LastOfSuit).Append(saved.LastOfTable).Zip(network.Linears()))
        {
            linear.weight.copy_(tensor(layer.Weights, [layer.Inputs, layer.Outputs]).t());
            linear.bias!.copy_(tensor(layer.Added));
        }

        return network;
    }

    public void Save(string file) => Network.Write(File.Create(file), [FirstLayerOf(suit), FirstLayerOf(table), .. Linears().Select(LayerOf)]);

    /// <summary>The same network once more: it answers while this one learns, with half the digits and twice as fast.</summary>
    public LearningNetwork Copy() => CopyIn(Processor.type == DeviceType.CUDA ? ScalarType.Float16 : ScalarType.Float32);

    /// <summary>The same network once more, as exact as this one.</summary>
    public LearningNetwork ExactCopy() => CopyIn(ScalarType.Float32);

    /// <summary>Takes over what another network has learned.</summary>
    public void Follow(LearningNetwork other)
    {
        using IDisposable forgets = no_grad();

        foreach ((Parameter own, Parameter others) in parameters.Zip(other.parameters))
        {
            own.copy_(others);
        }
    }

    /// <summary>Goes a part of the way towards another network.</summary>
    public void Approach(LearningNetwork other, double share)
    {
        using IDisposable forgets = no_grad();

        foreach ((Parameter own, Parameter others) in parameters.Zip(other.parameters))
        {
            own.lerp_(others, share);
        }
    }

    /// <summary>What the network expects of every call, sight after sight.</summary>
    public float[] Values(SightBuffer sights)
    {
        using IDisposable forgets = no_grad();
        using DisposeScope scope = NewDisposeScope();
        (Tensor suits, Tensor all) = Look(MarksOf(sights));

        return Numbers(CallsOf(Product(lastOfSuit, suits), Product(lastOfTable, all)));
    }

    /// <summary>For every sight the best of the cards that may be played there.</summary>
    /// <param name="sights">What the seats see.</param>
    /// <param name="allowed">The cards each of them may play, as bits.</param>
    public byte[] BestCards(SightBuffer sights, long[] allowed)
    {
        using IDisposable forgets = no_grad();
        using DisposeScope scope = NewDisposeScope();
        (Tensor suits, _) = Look(MarksOf(sights));
        Tensor values = CardsOf(Product(lastOfSuit, suits));
        Tensor bits = tensor(allowed).to(Processor).unsqueeze(1).bitwise_right_shift(arange(Card.Count, ScalarType.Int64, Processor)).bitwise_and(1);

        return values.masked_fill(bits.eq(0), NeverPlayed).argmax(1).to(ScalarType.Byte).cpu().bytes.ToArray();
    }

    /// <summary>
    /// Learns from questions with several answers whose outcome is known: above all by how much one answer is better than the others. What
    /// the round brings on the whole is mostly luck, so it counts less. And from every sight it learns who holds the hidden cards.
    /// </summary>
    public Lesson Learn(IReadOnlyList<Memory> memories)
    {
        using DisposeScope scope = NewDisposeScope();
        int batches = memories.Count / Batch;
        Sights sights = new([.. memories.Select(memory => memory.Sight)]);
        long[] numbers = new long[memories.Count * MostAnswers];
        float[] known = new float[numbers.Length];
        float[] gained = new float[numbers.Length];
        byte[] holding = new byte[memories.Count * Card.Count];
        int first = shape.IsForCards ? 0 : Card.Count;
        Parallel.For(0, memories.Count, i =>
        {
            memories[i].Holders.CopyTo(holding.AsSpan(i * Card.Count));

            for (int answer = 0; answer < memories[i].Answers.Count; answer++)
            {
                int at = (i * MostAnswers) + answer;
                numbers[at] = memories[i].Answers[answer].Number - first;
                known[at] = 1;
                gained[at] = memories[i].Gains[answer];
            }
        });
        Tensor answers = tensor(numbers).to(Processor).view(-1, MostAnswers);
        Tensor isKnown = tensor(known).to(Processor).view(-1, MostAnswers);
        Tensor gains = tensor(gained).to(Processor).view(-1, MostAnswers);
        Tensor usual = gains.sum(1) / isKnown.sum(1);
        Tensor better = (gains - usual.unsqueeze(1)) * isKnown;
        Tensor holders = tensor(holding).to(Processor).view(-1, Card.Count).to(ScalarType.Int64);
        Tensor sums = zeros(3, device: Processor);

        for (int step = 0; step < batches; step++)
        {
            using DisposeScope inner = NewDisposeScope();
            int from = step * Batch;
            Tensor mask = isKnown.narrow(0, from, Batch);
            (Tensor suits, Tensor all) = Look(sights.Slice(from, Batch));
            Tensor said = Product(lastOfSuit, suits).to(ScalarType.Float32);
            Tensor ofTable = Product(lastOfTable, all).to(ScalarType.Float32);
            Tensor values = (shape.IsForCards ? CardsOf(said) : CallsOf(said, ofTable)).gather(1, answers.narrow(0, from, Batch)) * mask;
            Tensor expected = values.sum(1) / mask.sum(1);
            Tensor compared = values - (expected.unsqueeze(1) * mask);
            Tensor differences = (compared - better.narrow(0, from, Batch)).square().sum(1).mean();
            Tensor onTheWhole = ((shape.IsForCards ? ofTable.squeeze(1) : expected) - usual.narrow(0, from, Batch)).square().mean();
            Tensor mistaken = nn.functional.cross_entropy(
                said.narrow(2, shape.SaysOfSuit - (Card.RanksPerSuit * Network.Others), Card.RanksPerSuit * Network.Others)
                    .reshape(-1, Network.Others),
                holders.narrow(0, from, Batch).reshape(-1) - 1,
                ignore_index: -1);
            optimizer.zero_grad();
            (differences + (shape.WeightOfTheWhole * onTheWhole) + (WeightOfHolders * mistaken)).backward();
            nn.utils.clip_grad_norm_(parameters, 1);
            optimizer.step();
            sums.add_(stack([onTheWhole.detach(), differences.detach(), mistaken.detach()]));
        }

        double[] off = [.. Numbers(sums).Select(sum => (double)sum / batches)];

        return new Lesson(Math.Sqrt(off[0]), Math.Sqrt(off[1]), off[2]);
    }

    public void Dispose()
    {
        optimizer.Dispose();
        Array.ForEach(modules, module => module.Dispose());
    }

    private LearningNetwork CopyIn(ScalarType precision)
    {
        LearningNetwork copy = new(shape, precision);
        copy.Follow(this);

        return copy;
    }

    // Beside a graphics card the library's own threads have nothing to do but wait, and that would take the processor away from the tables.
    private static Device FirstCard()
    {
        if (!cuda.is_available())
        {
            return CPU;
        }

        set_num_threads(1);

        return CUDA;
    }

    // In the order of the numbers of the answers.
    private static Tensor CallsOf(Tensor suits, Tensor all) =>
        cat(
            [
                all.narrow(1, 0, Network.OtherCalls),
                zeros(all.shape[0], Gap, all.dtype, Processor),
                suits.narrow(2, 0, Network.Heights).reshape(-1, Suits * Network.Heights),
                all.narrow(1, Network.OtherCalls, 2 * Network.Heights),
            ],
            1);

    // What the cards of all suits are worth, one after the other.
    private static Tensor CardsOf(Tensor suits) => suits.narrow(2, 0, Card.RanksPerSuit).reshape(-1, Card.Count);

    private static float[] Numbers(Tensor tensor) =>
        MemoryMarshal.Cast<byte, float>(tensor.to(ScalarType.Float32).contiguous().cpu().bytes).ToArray();

    private static NetworkLayer FirstLayerOf(EmbeddingBag bag) => new(
        (int)bag.weight!.shape[1],
        Numbers(bag.weight),
        new float[bag.weight.shape[1]]);

    private static NetworkLayer LayerOf(Linear linear) => new(
        (int)linear.weight.shape[0],
        Numbers(linear.weight.t()),
        Numbers(linear.bias!));

    // The weights are kept exactly and multiplied in a shorter form: several times as fast, and exact enough.
    private static Tensor Product(Linear linear, Tensor seen) =>
        nn.functional.linear(seen, linear.weight.to(seen.dtype), linear.bias!.to(seen.dtype));

    private static Tensor Shortened(Tensor seen) =>
        seen.dtype == ScalarType.Float32 && Processor.type == DeviceType.CUDA ? seen.to(ScalarType.BFloat16) : seen;

    private IEnumerable<Linear> Linears() => [.. exchanges, lastOfSuit, lastOfTable];

    // The same as Players.Networks.Look, for many sights at once.
    private (Tensor Suits, Tensor Table) Look(MarksOnCard marks)
    {
        Tensor ground = Shortened(table.forward(marks.Table, marks.TableStarts, null));
        Tensor suits = nn.functional.relu(
            Shortened(suit.forward(marks.Suits, marks.SuitStarts, null)).view(-1, Suits, ground.shape[1]) + ground.unsqueeze(1));
        Tensor all = nn.functional.relu(ground);

        for (int i = 0; i < exchanges.Count; i += 3)
        {
            Tensor both = cat([suits.sum(1) * Network.ShareOfSuits, all], 1);
            suits = nn.functional.relu(Product(exchanges[i], suits) + Product(exchanges[i + 1], both).unsqueeze(1));
            all = nn.functional.relu(Product(exchanges[i + 2], both));
        }

        return (suits, all + (suits.sum(1) * Network.ShareOfSuits));
    }

    private static MarksOnCard MarksOf(SightBuffer sights)
    {
        (Tensor suits, Tensor suitStarts) = ListsOf(sights.Suits);
        (Tensor tables, Tensor tableStarts) = ListsOf(sights.Tables);

        return new MarksOnCard(suits, suitStarts, tables, tableStarts);
    }

    // Without a copy on the way: the arrays stay as they are until the marks are on the card.
    private static (Tensor Marks, Tensor Starts) ListsOf(SightBuffer.Lists lists) => (
        from_array(lists.Marks).narrow(0, 0, lists.Starts[lists.Count]).to(Processor).to(ScalarType.Int32),
        from_array(lists.Starts).narrow(0, 0, lists.Count).to(Processor));

    /// <summary>How much a network sees and says, and how large it is.</summary>
    private sealed record Shape(int MarksOfSuit, int MarksOfTable, int SaysOfSuit, int SaysOfTable, int Width, int Exchanges)
    {
        public bool IsForCards => SaysOfSuit == Network.OfSuitInTricks;

        // A network for the cards says apart from them what the round will bring; of two calls it is their average.
        public double WeightOfTheWhole => IsForCards ? 0.1 : 0.4;
    }

    private sealed record MarksOnCard(Tensor Suits, Tensor SuitStarts, Tensor Table, Tensor TableStarts);

    /// <summary>Many packed sights on the graphics card: the lists of all suits one after the other, and those of the tables.</summary>
    private sealed class Sights
    {
        private readonly int[] suitStarts;
        private readonly int[] tableStarts;

        public Sights(IReadOnlyList<short[]> packed)
        {
            suitStarts = new int[(packed.Count * Suits) + 1];
            tableStarts = new int[packed.Count + 1];
            Parallel.For(0, packed.Count, i =>
            {
                for (int list = 0; list < Suits; list++)
                {
                    suitStarts[(i * Suits) + list + 1] = packed[i][list];
                }

                tableStarts[i + 1] = packed[i][Suits];
            });
            AddUp(suitStarts);
            AddUp(tableStarts);
            short[] suits = new short[suitStarts[^1]];
            short[] tables = new short[tableStarts[^1]];
            Parallel.For(
                0,
                packed.Count,
                i =>
                {
                    int length = suitStarts[(i + 1) * Suits] - suitStarts[i * Suits];
                    packed[i].AsSpan(Sight.Lists, length).CopyTo(suits.AsSpan(suitStarts[i * Suits]));
                    packed[i].AsSpan(Sight.Lists + length).CopyTo(tables.AsSpan(tableStarts[i]));
                });
            All = new MarksOnCard(
                OnCard(suits),
                tensor(suitStarts[..^1]).to(Processor),
                OnCard(tables),
                tensor(tableStarts[..^1]).to(Processor));
        }

        public MarksOnCard All { get; }

        public MarksOnCard Slice(int from, int count)
        {
            int suits = suitStarts[from * Suits];
            int tables = tableStarts[from];

            return new MarksOnCard(
                All.Suits.narrow(0, suits, suitStarts[(from + count) * Suits] - suits),
                All.SuitStarts.narrow(0, from * Suits, count * Suits) - suits,
                All.Table.narrow(0, tables, tableStarts[from + count] - tables),
                All.TableStarts.narrow(0, from, count) - tables);
        }

        // From how long each list is to where it begins.
        private static void AddUp(int[] lengths)
        {
            for (int i = 1; i < lengths.Length; i++)
            {
                lengths[i] += lengths[i - 1];
            }
        }

        private static Tensor OnCard(short[] marks) => tensor(marks).to(Processor).to(ScalarType.Int32);
    }
}
