using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SidiBarrani.Game.Rounds;
using SidiBarrani.Players.Networks;
using TorchSharp;
using TorchSharp.Modules;
using static TorchSharp.torch;

namespace SidiBarrani.Training;

/// <summary>
/// The learning side of a <see cref="Network"/>: the same layers, in the library that can improve them. Everything about
/// TorchSharp is in this class. It computes on the graphics card if the program was started with one.
/// </summary>
public sealed class LearningNetwork : IDisposable
{
    private const int Batch = 1024;
    private const int Epochs = 2;

    private static readonly Device Processor = cuda.is_available() ? CUDA : CPU;

    private readonly Sequential layers;
    private readonly Adam optimizer;

    private LearningNetwork(int width)
    {
        layers = nn.Sequential(
            nn.Linear(BiddingSight.Size, width),
            nn.ReLU(),
            nn.Linear(width, width),
            nn.ReLU(),
            nn.Linear(width, Answer.Count));
        layers.to(Processor);
        optimizer = optim.Adam(layers.parameters());
    }

    public double LearningRate
    {
        set
        {
            foreach (Adam.ParamGroup group in optimizer.ParamGroups.Cast<Adam.ParamGroup>())
            {
                group.LearningRate = value;
            }
        }
    }

    public static LearningNetwork New(int width) => new(width);

    public static LearningNetwork Load(string file)
    {
        IReadOnlyList<NetworkLayer> saved = Network.Read(File.OpenRead(file)).Layers;
        LearningNetwork network = new(saved[0].Added.Length);

        using (no_grad())
        {
            foreach ((NetworkLayer layer, Linear linear) in saved.Zip(network.Linears()))
            {
                linear.weight.copy_(tensor(layer.Weights, [layer.Added.Length, layer.Inputs]));
                linear.bias!.copy_(tensor(layer.Added));
            }
        }

        return network;
    }

    public void Save(string file) => Network.Write(
        File.Create(file),
        [.. Linears().Select(linear => new NetworkLayer((int)linear.weight.shape[1], Numbers(linear.weight), Numbers(linear.bias!)))]);

    /// <summary>What the network expects of every answer, one sight after the other.</summary>
    public float[] Values(float[] sights)
    {
        using IDisposable forgets = no_grad();
        using DisposeScope scope = NewDisposeScope();

        return Numbers(layers.forward(Sights(sights)));
    }

    /// <summary>Moves what was expected of the given answers towards what came of them. Returns how far apart they were.</summary>
    public float Learn(float[] sights, long[] answers, float[] results)
    {
        using DisposeScope scope = NewDisposeScope();
        Tensor given = tensor(answers).unsqueeze(1).to(Processor);
        Tensor wanted = tensor(results).unsqueeze(1).to(Processor);

        return Improve(sights, answers.Length, (values, rows) => nn.functional.mse_loss(values.gather(1, given[rows]), wanted[rows]));
    }

    /// <summary>Makes the given answers more likely than all others that were allowed.</summary>
    public float Imitate(float[] sights, long[] answers, bool[] forbidden)
    {
        using DisposeScope scope = NewDisposeScope();
        Tensor given = tensor(answers).to(Processor);
        Tensor excluded = tensor(forbidden, [answers.Length, Answer.Count]).to(Processor);

        return Improve(sights, answers.Length, (values, rows) => nn.functional.cross_entropy(values.masked_fill(excluded[rows], float.MinValue), given[rows]));
    }

    public void Dispose()
    {
        optimizer.Dispose();
        layers.Dispose();
    }

    private static Tensor Sights(float[] sights) => tensor(sights, [sights.Length / BiddingSight.Size, BiddingSight.Size]).to(Processor);

    private static float[] Numbers(Tensor tensor) => tensor.cpu().data<float>().ToArray();

    private IEnumerable<Linear> Linears() => layers.children().OfType<Linear>();

    private float Improve(float[] sights, int count, Func<Tensor, Tensor, Tensor> lossOf)
    {
        Tensor seen = Sights(sights);
        float last = 0;

        for (int epoch = 0; epoch < Epochs; epoch++)
        {
            Tensor order = randperm(count).to(Processor);

            for (int start = 0; start + Batch <= count; start += Batch)
            {
                using DisposeScope scope = NewDisposeScope();
                Tensor rows = order[TensorIndex.Slice(start, start + Batch)];
                optimizer.zero_grad();
                Tensor loss = lossOf(layers.forward(seen[rows]), rows);
                loss.backward();
                nn.utils.clip_grad_norm_(layers.parameters(), 1);
                optimizer.step();
                last = start == 0 ? loss.cpu().item<float>() : last;
            }
        }

        return last;
    }
}
