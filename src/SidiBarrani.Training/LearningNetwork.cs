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
    private const int Batch = 4096;
    private const double WeightOfHolders = 0.1;
    private const double SmallAtFirst = 0.1;
    private const double DoubtPerHeight = 0.08;

    // The numbers between the four other calls and the first bid, which mean nothing.
    private const int Gap = 24;

    private static readonly Device Processor = FirstCard();

    private readonly EmbeddingBag suit;
    private readonly EmbeddingBag table;
    private readonly IReadOnlyList<Linear> exchanges;
    private readonly Linear lastOfSuit;
    private readonly Linear lastOfTable;
    private readonly nn.Module[] modules;
    private readonly IReadOnlyList<Parameter> parameters;
    private readonly AdamW optimizer;

    private LearningNetwork(int width, int exchangeCount, ScalarType precision = ScalarType.Float32)
    {
        suit = nn.EmbeddingBag(Sight.OfSuit, width, mode: EmbeddingBagMode.Sum);
        table = nn.EmbeddingBag(Sight.OfTable, width, mode: EmbeddingBagMode.Sum);
        exchanges =
        [
            .. Enumerable.Range(0, exchangeCount)
                .SelectMany(_ => new[] { nn.Linear(width, width), nn.Linear(2 * width, width), nn.Linear(2 * width, width) })
        ];
        lastOfSuit = nn.Linear(width, Network.OfSuit);
        lastOfTable = nn.Linear(width, Network.OfTable);

        using (no_grad())
        {
            suit.weight!.mul_(SmallAtFirst);
            table.weight!.mul_(SmallAtFirst);
            lastOfSuit.weight.mul_(SmallAtFirst);
            lastOfTable.weight.mul_(SmallAtFirst);

            // Before anything is learned the higher bid looks worse; otherwise every absurd one would look better than an honest small
            // loss.
            Tensor doubts = arange(Network.Heights, ScalarType.Float32) * -DoubtPerHeight;
            lastOfSuit.bias!.narrow(0, 0, Network.Heights).copy_(doubts);
            lastOfTable.bias!.narrow(0, Network.OtherCalls, 2 * Network.Heights).copy_(cat([doubts, doubts]));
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

    public static LearningNetwork New() => new(Width, Exchanges);

    public static LearningNetwork Load(string file) => Of(Network.Read(File.OpenRead(file)));

    public static LearningNetwork Of(Network saved)
    {
        LearningNetwork network = new(saved.Width, saved.Exchanges.Count);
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

    public void Save(string file) => Network.Write(File.Create(file), [LayerOf(suit), LayerOf(table), .. Linears().Select(LayerOf)]);

    /// <summary>The same network once more: it answers while this one learns, with half the digits and twice as fast.</summary>
    public LearningNetwork Copy()
    {
        LearningNetwork copy = new(
            (int)suit.weight!.shape[1],
            exchanges.Count / 3,
            Processor.type == DeviceType.CUDA ? ScalarType.Float16 : ScalarType.Float32);
        copy.Follow(this);

        return copy;
    }

    /// <summary>Takes over what another network has learned.</summary>
    public void Follow(LearningNetwork other)
    {
        using IDisposable forgets = no_grad();

        foreach ((Parameter own, Parameter others) in parameters.Zip(other.parameters))
        {
            own.copy_(others);
        }
    }

    /// <summary>What the network expects of every call, sight after sight.</summary>
    public float[] Values(IReadOnlyList<short[]> sights)
    {
        using IDisposable forgets = no_grad();
        using DisposeScope scope = NewDisposeScope();
        (Tensor suits, Tensor all) = Look(new Sights(sights).All);

        return Numbers(CallsOf(Product(lastOfSuit, suits), Product(lastOfTable, all)).to(ScalarType.Float32));
    }

    /// <summary>
    /// Learns from questions with two answers whose outcome is known: what each of them brings, and above all by how much one is better
    /// than the other. And from every sight who holds the hidden cards.
    /// </summary>
    public Lesson Learn(IReadOnlyList<Memory> memories)
    {
        using DisposeScope scope = NewDisposeScope();
        int batches = memories.Count / Batch;
        Sights sights = new([.. memories.Select(memory => memory.Sight)]);
        Tensor isQuestion = OnCard([.. memories.Select(memory => memory.First is null ? 0f : 1f)]);
        Tensor first = OnCard([.. memories.Select(NumberOf(memory => memory.First))]);
        Tensor second = OnCard([.. memories.Select(NumberOf(memory => memory.Second))]);
        Tensor gainOfFirst = OnCard([.. memories.Select(memory => memory.GainOfFirst)]);
        Tensor gainOfSecond = OnCard([.. memories.Select(memory => memory.GainOfSecond)]);
        Tensor holders = tensor(memories.SelectMany(memory => memory.Holders).ToArray(), [memories.Count, Card.Count])
            .to(Processor)
            .to(ScalarType.Int64);
        Tensor each = arange(Batch, device: Processor);
        Tensor sums = zeros(3, device: Processor);

        for (int step = 0; step < batches; step++)
        {
            using DisposeScope inner = NewDisposeScope();
            int from = step * Batch;
            Tensor asked = isQuestion.narrow(0, from, Batch);
            Tensor questions = asked.sum();
            (Tensor suits, Tensor all) = Look(sights.Slice(from, Batch));
            Tensor said = Product(lastOfSuit, suits).to(ScalarType.Float32);
            Tensor values = CallsOf(said, Product(lastOfTable, all).to(ScalarType.Float32));
            Tensor offFirst = values[each, first.narrow(0, from, Batch)] - gainOfFirst.narrow(0, from, Batch);
            Tensor offSecond = values[each, second.narrow(0, from, Batch)] - gainOfSecond.narrow(0, from, Batch);
            Tensor gains = ((offFirst.square() + offSecond.square()) * asked).sum() / (2 * questions);
            Tensor differences = ((offFirst - offSecond).square() * asked).sum() / questions;
            Tensor holding = nn.functional.cross_entropy(
                said.narrow(2, Network.Heights, Card.RanksPerSuit * Network.Others).reshape(-1, Network.Others),
                holders.narrow(0, from, Batch).reshape(-1) - 1,
                ignore_index: -1);
            optimizer.zero_grad();
            (gains + differences + (WeightOfHolders * holding)).backward();
            nn.utils.clip_grad_norm_(parameters, 1);
            optimizer.step();
            sums.add_(stack([gains.detach(), differences.detach(), holding.detach()]));
        }

        double[] off = [.. Numbers(sums).Select(sum => (double)sum / batches)];

        return new Lesson(Math.Sqrt(off[0]), Math.Sqrt(off[1]), off[2]);
    }

    public void Dispose()
    {
        optimizer.Dispose();
        Array.ForEach(modules, module => module.Dispose());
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

    private static Func<Memory, long> NumberOf(Func<Memory, Answer?> answerOf) =>
        memory => (answerOf(memory)?.Number ?? Card.Count) - Card.Count;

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

    private static Tensor OnCard(float[] numbers) => tensor(numbers).to(Processor);

    private static Tensor OnCard(long[] numbers) => tensor(numbers).to(Processor);

    private static float[] Numbers(Tensor tensor) => MemoryMarshal.Cast<byte, float>(tensor.contiguous().cpu().bytes).ToArray();

    private static NetworkLayer LayerOf(EmbeddingBag bag) => new(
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
